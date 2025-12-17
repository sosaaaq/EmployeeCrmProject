using EmployeeCrm.Client.Services.Api;
using EmployeeCrm.Shared.Dtos;
namespace EmployeeCrm.Client.Services.Clients
{
    public class DepartmentClientService
    {
        private readonly DepartmentsApi _api;

        public DepartmentClientService(DepartmentsApi api)
        {
            _api = api;
        }

        public async Task<List<DepartmentListItem>> ListAsync(string? search = null, bool? isActive = null, CancellationToken ct = default)
        {
            var response = await _api.GetAsync(search, isActive, ct);
            return response;
        }
        public Task<DepartmentListItem?> GetAsync(int id, CancellationToken ct = default)
        {
            return _api.GetByIdAsync(id, ct);
        }
            

        public async Task<bool> CreateAsync(DepartmentCreateUpdateDto department, CancellationToken ct = default)
        {
            var dep = new
            {
                department.Name,
                department.IsActive
            };
            var resp = await _api.CreateAsync(dep, ct);
            return resp.IsSuccessStatusCode;

        }
          

        public async Task<bool> UpdateAsync(int id, DepartmentListItem dep, CancellationToken ct = default)
        {
            var body = new
            {
                dep.Name,
                dep.IsActive
            };
            var resp = await _api.UpdateAsync(id, body, ct);
            return resp.IsSuccessStatusCode;

        }
            

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {

            var resp= await _api.DeleteAsync(id, ct);
            return resp.IsSuccessStatusCode;
        }
          
    }
}


