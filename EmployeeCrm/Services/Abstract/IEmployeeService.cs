using EmployeeCrm.Shared.Dtos;
using EmployeeCrm.Models;

namespace EmployeeCrm.Services.Abstract;

public interface IEmployeeService
{
	Task<PagedResult<EmployeeListDto>> GetAsync(
		string? search,
		int? departmentId,
		bool? isActive,
		DateTime? hireDateFrom,
		DateTime? hireDateTo,
		int page,
		int pageSize,
		CancellationToken ct = default);

	Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default);
	Task<Employee> CreateAsync(EmployeeCreateUpdateDto dto, CancellationToken ct = default);
	Task<bool> UpdateAsync(int id, EmployeeCreateUpdateDto dto, CancellationToken ct = default);
	Task<bool> DeleteAsync(int id, CancellationToken ct = default);

}


