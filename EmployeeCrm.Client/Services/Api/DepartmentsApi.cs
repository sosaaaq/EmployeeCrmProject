using System.Net.Http.Json;
using EmployeeCrm.Shared.Dtos;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmployeeCrm.Client.Services.Api;

public class DepartmentsApi
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };
    public DepartmentsApi(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<DepartmentListItem>> GetAsync(string? search = null, bool? isActive = null, CancellationToken ct = default)
    {
        string Q(object? v) => v is null ? "" : Uri.EscapeDataString(v.ToString()!);
        var url = $"api/v1/departments?search={Q(search)}&isActive={isActive}";
        return await _http.GetFromJsonAsync<List<DepartmentListItem>>(url, _jsonOptions, ct) ?? new List<DepartmentListItem>();
    }

    public Task<DepartmentListItem?> GetByIdAsync(int id, CancellationToken ct = default)
    {
       return _http.GetFromJsonAsync<DepartmentListItem>($"api/v1/departments/{id}", _jsonOptions, ct);
    }

    public Task<HttpResponseMessage> CreateAsync(object body, CancellationToken ct = default)
    {
        return _http.PostAsJsonAsync("api/v1/departments", body, _jsonOptions, ct);
    }
 

    public Task<HttpResponseMessage> UpdateAsync(int id, object body, CancellationToken ct = default)
    {
        return _http.PutAsJsonAsync($"api/v1/departments/{id}", body, _jsonOptions, ct);
    }
       

    public Task<HttpResponseMessage> DeleteAsync(int id, CancellationToken ct = default)
    {
        return _http.DeleteAsync($"api/v1/departments/{id}", ct);
    }
        

}


