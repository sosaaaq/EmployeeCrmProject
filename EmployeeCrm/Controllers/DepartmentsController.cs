using Microsoft.AspNetCore.Authorization;
using EmployeeCrm.Models;
using EmployeeCrm.Shared.Dtos;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Controllers;
[ApiController]
[Route("api/v1/departments")]

public class DepartmentsController : ControllerBase
{
	private readonly IDepartmentService  _DepartmentService;
	public DepartmentsController(IDepartmentService DepartmentService) => _DepartmentService = DepartmentService;

	// GET /api/v1/departments?search=&isActive=
	[HttpGet]
	public Task<List<Department>> Get([FromQuery] string? search, [FromQuery] bool? isActive, CancellationToken ct)
	{
		return _DepartmentService.GetAsync(search, isActive, ct);
    }
		 

	// GET /api/v1/departments/{id}
	[HttpGet("{id:int}")]
	public async Task<ActionResult<Department>> GetById(int id, CancellationToken ct)
	{
		return (await _DepartmentService.GetByIdAsync(id, ct)) is { } d ? Ok(d) : NotFound();
    }
		

	// POST /api/v1/departments
	[HttpPost]
	public async Task<ActionResult<Department>> Create(DepartmentCreateUpdateDto dto, CancellationToken ct)
	{
		var d = await _DepartmentService.CreateAsync(dto, ct);
		return CreatedAtAction(nameof(GetById), new { id = d.Id }, d);
	}

	// PUT /api/v1/departments/{id}
	[HttpPut("{id:int}")]
	public async Task<IActionResult> Update(int id, DepartmentCreateUpdateDto dto, CancellationToken ct)
		=> await _DepartmentService.UpdateAsync(id, dto, ct) ? NoContent() : NotFound();

	// DELETE /api/v1/departments/{id}
	[HttpDelete("{id:int}")]
	public async Task<IActionResult> Delete(int id, CancellationToken ct)
	{
		try
		{
			return await _DepartmentService.DeleteAsync(id, ct) ? NoContent() : NotFound();
		}
		catch (DbUpdateException)
		{
			return Conflict(new { message = "Department has related employees and cannot be deleted." });
		}
	}
}