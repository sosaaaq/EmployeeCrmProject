using EmployeeCrm.Shared.Dtos;
using EmployeeCrm.Models;

namespace EmployeeCrm.Services.Abstract;

public interface IDepartmentService
{
	Task<List<Department>> GetAsync(string? search, bool? isActive, CancellationToken ct = default);
	Task<Department?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Department> CreateAsync(DepartmentCreateUpdateDto dto, CancellationToken ct = default);
	Task<bool> UpdateAsync(int id, DepartmentCreateUpdateDto dto, CancellationToken ct = default);
	Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}


