
using EmployeeCrm.Client.Services.Api;
using EmployeeCrm.Shared.Dtos;
using MudBlazor;
using Microsoft.AspNetCore.Components.Forms;

namespace EmployeeCrm.Client.Services.Clients
{
	public class EmployeesClient
	{
        private readonly ISnackbar _snackbar;
        private readonly EmployeesApi _api;
		public bool IsLoading { get; private set; }

		public EmployeesClient(EmployeesApi api,  ISnackbar snackbar)
		{
			_snackbar = snackbar;
            _api = api;
		}

		// High-level list/pagination API for list-style pages
		public async Task<PagedResult<EmployeeListDto>> LoadPageAsync(
			int page,
			int pageSize,
			string? search = null,
			int? departmentId = null,
			bool? isActive = null,
			CancellationToken ct = default)
		{
			try
			{
				IsLoading = true;
				var result = await _api.GetAsync(
					search: search,
					departmentId: departmentId,
					isActive: isActive,
					hireDateFrom: null,
					hireDateTo: null,
					page: page,
					pageSize: pageSize,
					ct: ct) ?? new PagedResult<EmployeeListDto>();
				return result;
			}
			finally
			{
				IsLoading = false;
			}
		}
       
        // CRUD helpers returning booleans to keep Razor simple
        public async Task<bool> CreateAsync(EmployeeCreateUpdateDto emp, CancellationToken ct = default)
		{
			var body = new
			{
				emp.FirstName,
				emp.LastName,
				emp.Email,
				emp.Phone,
				emp.EmpTitle,
				emp.Gender,
				emp.DepartmentId,
				emp.HireDate,
				emp.BirthDate,
				emp.Salary,
				emp.IsActive
			};
			var resp = await _api.CreateAsync(body, ct);
            _snackbar.Add("Employee created succesfully", Severity.Success);
            return resp.IsSuccessStatusCode;
		}

		public async Task<bool> UpdateAsync(int id, EmployeeDetailItem emp, CancellationToken ct = default)
		{
			var body = new
			{
				emp.FirstName,
				emp.LastName,
				emp.Email,
				emp.Phone,
				emp.EmpTitle,
				emp.Gender,
				emp.DepartmentId,
				emp.HireDate,
				emp.BirthDate,
				emp.Salary,
				emp.IsActive
			};
			var resp = await _api.UpdateAsync(id, body, ct);
            _snackbar.Add("Employee updated.", Severity.Success);
            return resp.IsSuccessStatusCode;
		}

		public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
		{
			var resp = await _api.DeleteAsync(id, ct);
            _snackbar.Add("Employee deleted", Severity.Error);
            return resp.IsSuccessStatusCode;
		}

		public Task<EmployeeDetailItem?> GetAsync(int id, CancellationToken ct = default)
			=> _api.GetByIdAsync(id, ct);
        public string GetExportUrl(string? search, int page, int pageSize,
    int? departmentId = null, bool? isActive = null,
    DateTime? hireDateFrom = null, DateTime? hireDateTo = null)
		{
           return _api.GetExportUrl(search, page, pageSize, departmentId, isActive, hireDateFrom, hireDateTo);
        }
     

        public Task<byte[]> ExportAsync(string? search, int page, int pageSize,
            int? departmentId = null, bool? isActive = null,
            DateTime? hireDateFrom = null, DateTime? hireDateTo = null,
            CancellationToken ct = default)
		{
			return _api.ExportAsync(search, page, pageSize, departmentId, isActive, hireDateFrom, hireDateTo, ct);
        }
             

        // Files
        public Task<List<EmployeeFileItem>?> ListFilesAsync(int id, CancellationToken ct = default)
		{
            return _api.ListFilesAsync(id, ct);

        }
 
        public async Task<EmployeeFileItem?> UploadFileAsync(int id, IBrowserFile file, CancellationToken ct = default)
        {
            try
            {
                var item = await _api.UploadFileAsync(id, file, ct);
                _snackbar.Add("File Updated", Severity.Success);
                return item;
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Update failed: {ex.Message}", Severity.Error);
                return null;
            }
        }

        public async Task<bool> DeleteFileAsync(int id, string fileName, CancellationToken ct = default)
        {
            var resp = await _api.DeleteFileAsync(id, fileName, ct);
            if (resp.IsSuccessStatusCode)
            {
                _snackbar.Add("Dosya silindi", Severity.Warning);
                return true;
            }
            _snackbar.Add("Silme başarısız", Severity.Error);
            return false;
        }
    }
}


