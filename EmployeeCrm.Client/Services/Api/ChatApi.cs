using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EmployeeCrm.Shared.Dtos;

namespace EmployeeCrm.Client.Services.Api
{
    public class ChatApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        public ChatApi(HttpClient http)
        {
            _http = http;
        }

        public async Task<ChatResponse?> AskAsync(string message, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(message)) return new ChatResponse { Answer = string.Empty };

            var body = new ChatRequest { Message = message };

            // Local timeout and limited retries to gracefully handle transient rate limits
            for (int attempt = 0; attempt < 3; attempt++)
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(25));
                try
                {
                    var resp = await _http.PostAsJsonAsync("api/v1/chat", body, _jsonOptions, cts.Token);
                    if ((int)resp.StatusCode == 429 || (int)resp.StatusCode == 503)
                    {
                        // Respect Retry-After header when present
                        int delayMs = 300 * (attempt + 1);
                        if (resp.Headers.TryGetValues("Retry-After", out var values))
                        {
                            var first = values.FirstOrDefault();
                            if (int.TryParse(first, out var sec)) delayMs = Math.Clamp(sec * 1000, 250, 60_000);
                            else if (DateTimeOffset.TryParse(first, out var until))
                                delayMs = (int)Math.Clamp((until - DateTimeOffset.UtcNow).TotalMilliseconds, 250, 60_000);
                        }
                        await Task.Delay(delayMs, cts.Token);
                        continue;
                    }

                    resp.EnsureSuccessStatusCode();
                    return await resp.Content.ReadFromJsonAsync<ChatResponse>(_jsonOptions, cts.Token);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    // timed out; retry
                    continue;
                }
            }

            return new ChatResponse { Answer = "İstek zaman aşımına uğradı. Lütfen tekrar deneyin." };
        }
    }
}


