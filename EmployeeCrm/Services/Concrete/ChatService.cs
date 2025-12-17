using System.Text;
using System.Text.Json;
using System.Linq;
using EmployeeCrm.Data;
using EmployeeCrm.Shared.Dtos;
using Microsoft.EntityFrameworkCore;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Services.Concrete
{
    public class ChatService : IChatService
    {
        private readonly AppDbContext _db;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        // Simple process-wide cooldown to avoid hammering Gemini when rate-limited
        private static DateTimeOffset _geminiCooldownUntil = DateTimeOffset.MinValue;
        private static int _cooldownBackoffMs = 0;
        private static readonly object _rateLock = new();

        private static string NormalizeText(string value)
        {
            return value.Trim().ToLowerInvariant();
        }

        private static (string intent, string? department) InferIntent(string message, List<string> deptNames)
        {
            var m = (message ?? string.Empty).ToLowerInvariant();
            string? matchedDept = null;
            foreach (var d in deptNames)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                if (m.Contains(d.ToLowerInvariant())) { matchedDept = d; break; }
            }
            if (m.Contains("kaç kişi") || m.Contains("kac kisi") || m.Contains("sayısı") || m.Contains("sayi"))
            {
                if (matchedDept != null) return ("department_employee_count", matchedDept);
                if (m.Contains("toplam") || m.Contains("genel") || m.Contains("hepsi")) return ("global_employee_count", null);
            }
            if (m.Contains("departman say") || m.Contains("kaç departman") || m.Contains("kac departman"))
                return ("department_count", null);
            if (m.Contains("doğum günü") || m.Contains("dogum gunu") || m.Contains("yaklaşan doğum") || m.Contains("yakin dogum"))
                return ("upcoming_birthdays", null);
            return ("fallback", null);
        }

        public ChatService(AppDbContext db, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _db = db;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<ChatResponse> AskAsync(ChatRequest request, CancellationToken ct = default)
        {
            // Use Gemini only (OpenAI removed per requirements)
            var useGemini = _configuration.GetValue<bool?>("Gemini:Enabled") ?? false;
            var geminiKey = _configuration["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            var geminiModel = _configuration["Gemini:Model"] ?? "gemini-1.5-flash";
            string? text = null;
            string? providerUsed = null;
            int? lastStatus = null;
            string? lastReason = null;
            string? lastError = null;
            var deptNames = await _db.Departments
                .Select(d => d.Name)
                .ToListAsync(ct);

            if (useGemini && !string.IsNullOrWhiteSpace(geminiKey))
            {
                // If we're currently in cooldown window, skip remote call early
                var now = DateTimeOffset.UtcNow;
                DateTimeOffset cooldownCopy;
                lock (_rateLock) { cooldownCopy = _geminiCooldownUntil; }
                if (cooldownCopy > now)
                {
                    var waitMs = (int)Math.Max(0, (cooldownCopy - now).TotalMilliseconds);
                    return new ChatResponse { Answer = $"Gemini geçici olarak yoğun. Lütfen {(int)Math.Ceiling(waitMs / 1000.0)} sn sonra tekrar deneyin." };
                }
                var deptList = string.Join(", ", deptNames);
                var prompt = $@"Görevin: Türkçe bir kullanıcı mesajından NIYET (intent) ve departmanı çıkar, sadece JSON döndür.
Mesaj: {request.Message}
Geçerli departman adları (tam eşleşme kullan): [{deptList}]
Kurallar:
- intent: department_employee_count | global_employee_count | department_count | upcoming_birthdays | fallback
- department_employee_count YALNIZCA departman adı listede birebir eşleşirse seçilebilir.
- Eşleşme yoksa: intent = fallback ve department = null olmalı.
- Sadece JSON ver, açıklama ekleme.";
                var httpG = _httpClientFactory.CreateClient();
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{geminiModel}:generateContent?key={Uri.EscapeDataString(geminiKey)}";
                var gBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[] { new { text = prompt } }
                        }
                    },
                    generationConfig = new { temperature = 0, response_mime_type = "application/json" }
                };
                using var gContent = new StringContent(JsonSerializer.Serialize(gBody), Encoding.UTF8, "application/json");
                // retry with exponential backoff for rate limiting
                for (int attempt = 0; attempt < 3 && string.IsNullOrWhiteSpace(text); attempt++)
                {
                    var gResp = await httpG.PostAsync(url, gContent, ct);
                    if (gResp.IsSuccessStatusCode)
                    {
                        var gJson = await gResp.Content.ReadAsStringAsync(ct);
                        using var gDoc = JsonDocument.Parse(gJson);
                        // Gemini text path: candidates[0].content.parts[0].text
                        if (gDoc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
                        {
                            var parts = cands[0].GetProperty("content").GetProperty("parts");
                            if (parts.GetArrayLength() > 0)
                            {
                                var builder = new StringBuilder();
                                for (int i = 0; i < parts.GetArrayLength(); i++)
                                {
                                    if (parts[i].TryGetProperty("text", out var t))
                                    {
                                        builder.Append(t.GetString());
                                        builder.Append('\n');
                                    }
                                }
                                var candidateText = builder.ToString();
                                if (!string.IsNullOrWhiteSpace(candidateText))
                                {
                                    text = candidateText;
                                    providerUsed = "gemini";
                                }
                            }
                        }
                    }
                    else
                    {
                        lastStatus = (int)gResp.StatusCode;
                        lastReason = gResp.ReasonPhrase;
                        lastError = await gResp.Content.ReadAsStringAsync(ct);
                        Console.WriteLine($"Gemini API Error Status: {lastStatus} {lastReason}");
                        Console.WriteLine($"Gemini API Error Body: {lastError}");
                        if (lastStatus == 429 || lastStatus == 503)
                        {
                            // Respect Retry-After if present
                            int delayMs;
                            if (gResp.Headers.TryGetValues("Retry-After", out var values))
                            {
                                var first = values.FirstOrDefault();
                                if (int.TryParse(first, out var seconds)) delayMs = Math.Clamp(seconds * 1000, 250, 60_000);
                                else if (DateTimeOffset.TryParse(first, out var until)) delayMs = (int)Math.Clamp((until - DateTimeOffset.UtcNow).TotalMilliseconds, 250, 60_000);
                                else delayMs = 300 * (attempt + 1) + Random.Shared.Next(0, 250);
                            }
                            else
                            {
                                delayMs = 300 * (attempt + 1) + Random.Shared.Next(0, 250);
                            }
                            // Update global cooldown window
                            lock (_rateLock)
                            {
                                _cooldownBackoffMs = _cooldownBackoffMs == 0 ? delayMs : Math.Min(_cooldownBackoffMs * 2, 60_000);
                                _geminiCooldownUntil = DateTimeOffset.UtcNow.AddMilliseconds(_cooldownBackoffMs);
                            }
                            try { await Task.Delay(delayMs, ct); } catch { }
                            continue;
                        }
                        break;
                    }
                }
            }

            // If Gemini didn't produce output or not configured, return a clear message
            if (string.IsNullOrWhiteSpace(text))
            {
                // Heuristic fallback: basit niyet/varlık çıkarımı ile cevap üret
                var (inferredIntent, inferredDepartment) = InferIntent(request.Message, deptNames);
                providerUsed = "heuristic";
                switch (inferredIntent)
                {
                    case "department_employee_count" when !string.IsNullOrWhiteSpace(inferredDepartment):
                        {
                            var deptLower = NormalizeText(inferredDepartment!);
                            var count = await _db.Employees
                                .Where(e => e.IsActive && e.Department != null && NormalizeText(e.Department!.Name) == deptLower)
                                .CountAsync(ct);
                            var answer = $"{inferredDepartment} departmanında {count} aktif çalışan var.";
                            return new ChatResponse
                            {
                                Intent = inferredIntent,
                                Answer = answer,
                                Data = new Dictionary<string, object> { { "department", deptLower }, { "count", count } },
                                Provider = providerUsed
                            };
                        }
                    case "global_employee_count":
                        {
                            var count = await _db.Employees.CountAsync(ct);
                            return new ChatResponse { Intent = inferredIntent, Answer = $"Toplam {count} çalışan var.", Data = new Dictionary<string, object> { { "count", count } }, Provider = providerUsed };
                        }
                    case "department_count":
                        {
                            var depCount = await _db.Departments.CountAsync(ct);
                            return new ChatResponse { Intent = inferredIntent, Answer = $"Toplam {depCount} departman var.", Data = new Dictionary<string, object> { { "count", depCount } }, Provider = providerUsed };
                        }
                    case "upcoming_birthdays":
                        {
                            var today = DateOnly.FromDateTime(DateTime.UtcNow);
                            var horizon = today.AddDays(30);
                            var employees = await _db.Employees
                                .Where(e => e.BirthDate != null && e.IsActive)
                                .Select(e => new { e.FirstName, e.LastName, e.BirthDate })
                                .ToListAsync(ct);
                            var upcoming = new List<(string name, DateTime date)>();
                            foreach (var e in employees)
                            {
                                var birth = DateOnly.FromDateTime(e.BirthDate!.Value);
                                var next = new DateOnly(today.Year, birth.Month, Math.Min(birth.Day, DateTime.DaysInMonth(today.Year, birth.Month)));
                                if (next < today)
                                {
                                    var ny = today.Year + 1;
                                    next = new DateOnly(ny, birth.Month, Math.Min(birth.Day, DateTime.DaysInMonth(ny, birth.Month)));
                                }
                                if (next <= horizon) upcoming.Add(($"{e.FirstName} {e.LastName}", next.ToDateTime(TimeOnly.MinValue)));
                            }
                            upcoming = upcoming.OrderBy(x => x.date).Take(10).ToList();
                            var data = upcoming.Select(u => new { name = u.name, date = u.date.ToString("yyyy-MM-dd") }).ToList();
                            var answer = upcoming.Count == 0 ? "Önümüzdeki 30 gün içinde doğum günü yok." :
                                "Önümüzdeki 30 gün içinde doğum günü olanlar: " + string.Join(", ", upcoming.Select(u => $"{u.name} ({u.date:dd MMMM})"));
                            return new ChatResponse { Intent = inferredIntent, Answer = answer, Data = new Dictionary<string, object> { { "items", data } }, Provider = providerUsed };
                        }
                    default:
                        {
                            var msg = lastStatus is null
                                ? "Gemini çağrısı yapılamadı. Lütfen internet bağlantısını ve API anahtarını kontrol edin."
                                : $"Gemini çağrısı başarısız (HTTP {lastStatus} {lastReason}).";
                            return new ChatResponse { Intent = "fallback", Answer = msg, Data = (lastError is null ? null : new Dictionary<string, object> { { "error", lastError } }), Provider = providerUsed };
                        }
                }
            }

            // Try to parse the assistant content as JSON
            string intent = "fallback";
            string? department = null;
            try
            {
                using var intentDoc = JsonDocument.Parse(text);
                if (intentDoc.RootElement.TryGetProperty("intent", out var i)) intent = i.GetString() ?? intent;
                if (intentDoc.RootElement.TryGetProperty("department", out var d)) department = d.ValueKind == JsonValueKind.Null ? null : d.GetString();

                // Guard: if model labeled department_employee_count but department is missing, downgrade to fallback
                if (intent == "department_employee_count" && string.IsNullOrWhiteSpace(department))
                {
                    intent = "fallback";
                }
            }
            catch
            {
                // If parsing failed, keep fallback
            }

            // Helper: Ask Gemini to format a natural Turkish answer using supplied data
            async Task<string> GenerateAnswerWithGeminiAsync(string systemPrompt, CancellationToken token)
            {
                try
                {
                    var http = _httpClientFactory.CreateClient();
                    var url2 = $"https://generativelanguage.googleapis.com/v1beta/models/{geminiModel}:generateContent?key={Uri.EscapeDataString(geminiKey)}";
                    var body = new
                    {
                        contents = new[]
                        {
                            new { parts = new object[] { new { text = systemPrompt } } }
                        },
                        generationConfig = new { temperature = 0.2 }
                    };
                    using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        var resp = await http.PostAsync(url2, content, token);
                        if (resp.IsSuccessStatusCode)
                        {
                            var json = await resp.Content.ReadAsStringAsync(token);
                            using var doc = JsonDocument.Parse(json);
                            if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
                            {
                                var parts = cands[0].GetProperty("content").GetProperty("parts");
                                var sb = new StringBuilder();
                                for (int i = 0; i < parts.GetArrayLength(); i++)
                                {
                                    if (parts[i].TryGetProperty("text", out var t)) sb.Append(t.GetString());
                                }
                                return sb.ToString();
                            }
                            return systemPrompt;
                        }
                        else if ((int)resp.StatusCode == 429 || (int)resp.StatusCode == 503)
                        {
                            var delay = 300 * (attempt + 1) + Random.Shared.Next(0, 250);
                            try { await Task.Delay(delay, token); } catch { }
                            continue;
                        }
                        else
                        {
                            return systemPrompt;
                        }
                    }
                    return systemPrompt;
                }
                catch
                {
                    return systemPrompt;
                }
            }

            if (intent == "department_employee_count" && !string.IsNullOrWhiteSpace(department))
            {
                var deptLower = department!.Trim().ToLowerInvariant();
                var count = await _db.Employees.Where(e => e.IsActive && e.Department != null && e.Department.Name.ToLower() == deptLower).CountAsync(ct);
                var prompt = $"Kullanıcının sorusuna Türkçe, kısa ve net bir yanıt oluştur.\n" +
                             $"Kullanıcı mesajı: {request.Message}\n" +
                             $"Veriler: departman='{department}', aktifCalisanSayisi={count}.\n" +
                             "Sadece son cevabı ver, ek açıklama veya JSON ekleme.";
                var final = await GenerateAnswerWithGeminiAsync(prompt, ct);
                return new ChatResponse { Intent = intent, Answer = final, Data = new Dictionary<string, object> { { "department", deptLower }, { "count", count } }, Provider = providerUsed };
            }
            if (intent == "global_employee_count")
            {
                var count = await _db.Employees.CountAsync(ct);
                var prompt = $"Kullanıcı mesajını yanıtla ve toplam çalışan sayısını kullan.\n" +
                             $"Kullanıcı mesajı: {request.Message}\n" +
                             $"Veri: toplamCalisanSayisi={count}.\n" +
                             "Türkçe, doğal ve kısa bir cevap ver.";
                var final = await GenerateAnswerWithGeminiAsync(prompt, ct);
                return new ChatResponse { Intent = intent, Answer = final, Data = new Dictionary<string, object> { { "count", count } }, Provider = providerUsed };
            }

            if (intent == "department_count")
            {
                var depCount = await _db.Departments.CountAsync(ct);
                var prompt = $"Kullanıcı mesajını yanıtla ve toplam departman sayısını kullan.\n" +
                             $"Kullanıcı mesajı: {request.Message}\n" +
                             $"Veri: toplamDepartmanSayisi={depCount}.\n" +
                             "Türkçe, anlaşılır ve kısa bir cevap üret.";
                var final = await GenerateAnswerWithGeminiAsync(prompt, ct);
                return new ChatResponse { Intent = intent, Answer = final, Data = new Dictionary<string, object> { { "count", depCount } }, Provider = providerUsed };
            }

            if (intent == "upcoming_birthdays")
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                var horizon = today.AddDays(30);
                // Tüm aktif çalışanlardan doğum günü ay/gün eşleşmesine göre yaklaşanları bul
                var employees = await _db.Employees
                    .Where(e => e.BirthDate != null && e.IsActive)
                    .Select(e => new { e.FirstName, e.LastName, e.BirthDate })
                    .ToListAsync(ct);

                var upcoming = new List<(string name, DateTime date)>();
                foreach (var e in employees)
                {
                    var birth = DateOnly.FromDateTime(e.BirthDate!.Value);
                    var next = new DateOnly(today.Year, birth.Month, Math.Min(birth.Day, DateTime.DaysInMonth(today.Year, birth.Month)));
                    if (next < today)
                    {
                        var nextYear = today.Year + 1;
                        next = new DateOnly(nextYear, birth.Month, Math.Min(birth.Day, DateTime.DaysInMonth(nextYear, birth.Month)));
                    }
                    if (next <= horizon)
                        upcoming.Add(($"{e.FirstName} {e.LastName}", next.ToDateTime(TimeOnly.MinValue)));
                }

                upcoming = upcoming.OrderBy(x => x.date).Take(10).ToList();
                var data = upcoming.Select(u => new { name = u.name, date = u.date.ToString("yyyy-MM-dd") }).ToList();

                var listForPrompt = string.Join("\n", upcoming.Select(u => $"- {u.name}: {u.date:dd MMMM}"));
                var prompt = $"Kullanıcının yaklaşan doğum günleri isteğine Türkçe kısa bir özet ver.\n" +
                             $"Önümüzdeki 30 gün içinde doğum günü olanlar (tarih ve ad):\n{listForPrompt}\n" +
                             "Liste boşsa bunu nazikçe belirt.";
                var final = await GenerateAnswerWithGeminiAsync(prompt, ct);
                return new ChatResponse { Intent = intent, Answer = final, Data = new Dictionary<string, object> { { "items", data } }, Provider = providerUsed };
            }

            // Fallback: modeli ham çıktısıyla yanıtla
            var fallbackText = !string.IsNullOrWhiteSpace(text) ? text : "Bu soruyu şu an cevaplayamıyorum.";
            return new ChatResponse { Intent = intent, Answer = fallbackText, Provider = providerUsed };
        }
    }
}


