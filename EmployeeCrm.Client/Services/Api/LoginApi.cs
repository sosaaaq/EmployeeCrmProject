using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmployeeCrm.Client.Services.Api
{
    public class LoginApi
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        public LoginApi(HttpClient http)
        {
            _http = http;
        }

        public async Task<string?> LoginAsync(string user, string pass, CancellationToken ct = default)
        {
            var resp = await _http.PostAsJsonAsync("api/v1/login/login", new { userName = user, password = pass }, _jsonOptions, ct);
            if (!resp.IsSuccessStatusCode) return null;
            var doc = await resp.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions, ct);
            return doc.TryGetProperty("token", out var t) ? t.GetString() : null;
        }
    }
}
