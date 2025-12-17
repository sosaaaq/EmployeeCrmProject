using EmployeeCrm.Data;
using EmployeeCrm.Shared.Dtos;
using EmployeeCrm.Models;
using Microsoft.EntityFrameworkCore;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Services.Concrete;

public sealed class EmployeeService : IEmployeeService
{
	private readonly AppDbContext _db;
	public EmployeeService(AppDbContext db)
	{
		_db = db;
	}

	public async Task<PagedResult<EmployeeListDto>> GetAsync( //sortlar� kald�r
		string? search,
		int? departmentId,
		bool? isActive,
		DateTime? hireDateFrom,
		DateTime? hireDateTo,
		int page,
		int pageSize,
		CancellationToken ct = default)
	{
		if (page < 1) page = 1;
		if (pageSize < 1) pageSize = 30;
		if (pageSize > 100) pageSize = 100;

		IQueryable<Employee> filter = _db.Employees //q yerine employe
			.Include(e => e.Department)
			.AsNoTracking();

		if (!string.IsNullOrWhiteSpace(search)) //case senstitive 
            filter = filter.Where(e => e.FirstName.Contains(search) || e.LastName.Contains(search) || e.Email.Contains(search ));
		if (departmentId.HasValue)
            filter = filter.Where(e => e.DepartmentId == departmentId.Value);
		if (isActive.HasValue)
            filter = filter.Where(e => e.IsActive == isActive.Value);
		if (hireDateFrom.HasValue)
            filter = filter.Where(e => e.HireDate >= hireDateFrom.Value);
		if (hireDateTo.HasValue)
            filter = filter.Where(e => e.HireDate <= hireDateTo.Value);

		

		var total = await filter.CountAsync(ct); // control ekle ifle 

		var employees = await filter  // items yerine employees
            .Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(e => new EmployeeListDto
			{
				Id = e.Id,
				FirstName = e.FirstName,
				LastName = e.LastName,
				Email = e.Email,
				DepartmentId = e.DepartmentId,
				DepartmentName = e.Department != null ? e.Department.Name : string.Empty,
				EmpTitle = e.EmpTitle,
				Gender = e.Gender,
				Salary=e.Salary,
				BirthDate = e.BirthDate,
				HireDate = e.HireDate,
				IsActive = e.IsActive
			})
			.ToListAsync(ct);

		return new PagedResult<EmployeeListDto>
		{
			Items = employees,
			TotalCount = total,
			Page = page,
			PageSize = pageSize
		};
	}

	public Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default)
	{
		return _db.Employees.AsNoTracking().Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id, ct);
    }
		

	public async Task<Employee> CreateAsync(EmployeeCreateUpdateDto dto, CancellationToken ct = default)  
	{
		var employee = new Employee  // employee
		{
			FirstName = dto.FirstName,
			LastName = dto.LastName,
			Email = dto.Email,
			Phone = dto.Phone,
			EmpTitle = dto.EmpTitle,
			Gender = dto.Gender,
			BirthDate = dto.BirthDate,
			DepartmentId = dto.DepartmentId,
			HireDate = dto.HireDate!.Value,
			Salary = dto.Salary,
			IsActive = dto.IsActive
		};
		_db.Employees.Add(employee);
		await _db.SaveChangesAsync(ct);
		return employee;
	}

	public async Task<bool> UpdateAsync(int id, EmployeeCreateUpdateDto dto, CancellationToken ct = default)
	{
		var employee = await _db.Employees.FindAsync([id], ct);
		if (employee is null) return false;
        employee.FirstName = dto.FirstName;
        employee.LastName = dto.LastName;
        employee.Email = dto.Email;
        employee.Phone = dto.Phone;
        employee.EmpTitle = dto.EmpTitle;
        employee.Gender = dto.Gender;
        employee.BirthDate = dto.BirthDate;
        employee.DepartmentId = dto.DepartmentId;
        employee.HireDate = dto.HireDate!.Value;
        employee.Salary = dto.Salary;
        employee.IsActive = dto.IsActive;

		await _db.SaveChangesAsync(ct);
		return true;
	}


	public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
	{
		var employee = await _db.Employees.FindAsync([id], ct);
		if (employee is null) return false;
		_db.Employees.Remove(employee);
		await _db.SaveChangesAsync(ct);
		return true;
	}
}


