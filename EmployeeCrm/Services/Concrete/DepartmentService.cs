using EmployeeCrm.Data;
using EmployeeCrm.Shared.Dtos;
using EmployeeCrm.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Services.Concrete;

public sealed class DepartmentService : IDepartmentService
{
	private readonly AppDbContext _db;
	public DepartmentService(AppDbContext db)
	{
		_db = db;
	}

	public async Task<List<Department>> GetAsync(string? search, bool? isActive, CancellationToken ct = default)
	{
		IQueryable<Department> departments = _db.Departments.AsNoTracking();
		if (!string.IsNullOrWhiteSpace(search)) departments = departments.Where(d => d.Name.Contains(search)); //case senstive
		if (isActive.HasValue) departments = departments.Where(d => d.IsActive == isActive.Value);
		return await departments.OrderBy(d => d.Name).ToListAsync(ct);
	}

	public Task<Department?> GetByIdAsync(int id, CancellationToken ct = default)
	{
		return _db.Departments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
    }
		

	public async Task<Department> CreateAsync(DepartmentCreateUpdateDto dto, CancellationToken ct = default)
	{
		var department = new Department
		{ 
			Name = dto.Name,
			IsActive = dto.IsActive 
		};

		_db.Departments.Add(department);
		await _db.SaveChangesAsync(ct);
		return department;
	}

	public async Task<bool> UpdateAsync(int id, DepartmentCreateUpdateDto dto, CancellationToken ct = default)
	{
		var department = await _db.Departments.FindAsync([id], ct);
		if (department is null) return false;
        department.Name = dto.Name;
        department.IsActive = dto.IsActive;
		await _db.SaveChangesAsync(ct);
		return true;
	}

	public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
	{
		var department = await _db.Departments.FindAsync([id], ct);
		if (department is null) return false;
		_db.Departments.Remove(department);
		await _db.SaveChangesAsync(ct);
		return true;
	}
}


