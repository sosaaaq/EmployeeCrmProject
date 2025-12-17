
using EmployeeCrm.Shared.Dtos;
using System;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EmployeeCrm.Client.Services.Api;

public class EmployeesApi
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };
    public EmployeesApi(HttpClient http) => _http = http;

    public async Task<PagedResult<EmployeeListDto>?> GetAsync(
        string? search, int? departmentId, bool? isActive,
        DateTime? hireDateFrom, DateTime? hireDateTo,
        int page = 1, int pageSize = 30,
        CancellationToken ct = default)
    {
        string Q(object? v) => v is null ? "" : Uri.EscapeDataString(v.ToString()!);
        var url = $"api/v1/employees?search={Q(search)}&departmentId={departmentId}&isActive={isActive}" +
                  $"&hireDateFrom={hireDateFrom:O}&hireDateTo={hireDateTo:O}&page={page}&pageSize={pageSize}";
        return await _http.GetFromJsonAsync<PagedResult<EmployeeListDto>>(url, _jsonOptions, ct);
    }

    public Task<HttpResponseMessage> CreateAsync(object body, CancellationToken ct = default)
    {
        return _http.PostAsJsonAsync("api/v1/employees", body, _jsonOptions, ct);
    }
       

    public Task<HttpResponseMessage> UpdateAsync(int id, object body, CancellationToken ct = default)
    {
        return _http.PutAsJsonAsync($"api/v1/employees/{id}", body, _jsonOptions, ct);
    }
       
    public Task<HttpResponseMessage> DeleteAsync(int id, CancellationToken ct = default)
    {
     return   _http.DeleteAsync($"api/v1/employees/{id}", ct);

    }
 
    public Task<EmployeeDetailItem?> GetByIdAsync(int id, CancellationToken ct = default)
    {
       return _http.GetFromJsonAsync<EmployeeDetailItem>($"api/v1/employees/{id}", _jsonOptions, ct);
    }
         
     public string GetExportUrl(
     string? search, int page, int pageSize,
     int? departmentId = null, bool? isActive = null,
     DateTime? hireDateFrom = null, DateTime? hireDateTo = null)
    {
        string Q(object? v) => v is null ? "" : Uri.EscapeDataString(v.ToString()!);
        return $"api/v1/employees/export?search={Q(search)}&departmentId={departmentId}&isActive={isActive}" +
               $"&hireDateFrom={hireDateFrom:O}&hireDateTo={hireDateTo:O}&page={page}&pageSize={pageSize}";
    }

    public async Task<byte[]> ExportAsync(
        string? search, int page, int pageSize,
        int? departmentId = null, bool? isActive = null,
        DateTime? hireDateFrom = null, DateTime? hireDateTo = null,
        CancellationToken ct = default)
    {
        var url = GetExportUrl(search, page, pageSize, departmentId, isActive, hireDateFrom, hireDateTo);
        var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsByteArrayAsync(ct);
    }

    // Files
    public Task<List<EmployeeFileItem>?> ListFilesAsync(int id, CancellationToken ct = default)
    {
        return _http.GetFromJsonAsync<List<EmployeeFileItem>>($"api/v1/employees/{id}/files", _jsonOptions, ct);
    }
        

    public async Task<EmployeeFileItem?> UploadFileAsync(int id, IBrowserFile file, CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        var stream = file.OpenReadStream(long.MaxValue, ct);
        content.Add(new StreamContent(stream), "file", file.Name);
        var resp = await _http.PostAsync($"api/v1/employees/{id}/files", content, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<EmployeeFileItem>(_jsonOptions, ct);
    }

    public Task<HttpResponseMessage> DeleteFileAsync(int id, string fileName, CancellationToken ct = default)
    {
       return _http.DeleteAsync($"api/v1/employees/{id}/files/{Uri.EscapeDataString(fileName)}", ct);
    }
  
}
