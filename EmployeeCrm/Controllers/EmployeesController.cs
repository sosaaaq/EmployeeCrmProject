using ClosedXML.Excel;
using EmployeeCrm.Models;
using EmployeeCrm.Services.Abstract;
using EmployeeCrm.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
namespace EmployeeCrm.Controllers;
//[Authorize(Policy = "AdminOnly")]
[ApiController]
[Route("api/v1/employees")]

public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeservice;
    private readonly IEmployeeFileService _files;

    public EmployeesController(IEmployeeService svc, IEmployeeFileService files)
    {
        _employeeservice = svc;
        _files = files;
    }
    [HttpGet]
	public Task<PagedResult<EmployeeListDto>> Get(
		[FromQuery] string? search,
		[FromQuery] int? departmentId,
		[FromQuery] bool? isActive,
		[FromQuery] DateTime? hireDateFrom,
		[FromQuery] DateTime? hireDateTo,
		[FromQuery] int page = 1,
		[FromQuery] int pageSize = 30,

		CancellationToken ct = default)
	{
        return _employeeservice.GetAsync(search, departmentId, isActive, hireDateFrom, hireDateTo, page, pageSize, ct);
    }

	[HttpGet("{id:int}")]
	public async Task<ActionResult<EmployeeDetailItem>> GetById(int id, CancellationToken ct)
	{
		var e = await _employeeservice.GetByIdAsync(id, ct);
		if (e is null)
		{
			return NotFound();
		}
		var dto = new EmployeeDetailItem
		{
			Id = e.Id,
			FirstName = e.FirstName,
			LastName = e.LastName,
			Email = e.Email,
			Phone = e.Phone,
			EmpTitle = e.EmpTitle,
			Gender = e.Gender,
			DepartmentId = e.DepartmentId,
			DepartmentName = e.Department?.Name ?? string.Empty,
			BirthDate = e.BirthDate,
			HireDate = e.HireDate,
			Salary = e.Salary,
			IsActive = e.IsActive,
			Files = await _files.ListAsync(e.Id, ct)
		};
      
        return Ok(dto);
	}

	[HttpPost]
    public async Task<ActionResult<Employee>> Create([FromBody] EmployeeCreateUpdateDto dto, CancellationToken ct)
    {
		var e = await _employeeservice.CreateAsync(dto, ct);
		return CreatedAtAction(nameof(GetById), new { id = e.Id }, e);
	}

	[HttpPut("{id:int}")]
	public async Task<IActionResult> Update(int id, [FromBody] EmployeeCreateUpdateDto dto, CancellationToken ct)
	{
        return await _employeeservice.UpdateAsync(id, dto, ct) ? NoContent() : NotFound();
    }
		

	[HttpDelete("{id:int}")]
	public async Task<IActionResult> Delete(int id, CancellationToken ct)
	{
      return  await _employeeservice.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
		

	[HttpGet("export")]
	public async Task<IActionResult> Export(
     [FromQuery] string? search,
    [FromQuery] int? departmentId,
    [FromQuery] bool? isActive,
    [FromQuery] DateTime? hireDateFrom,
    [FromQuery] DateTime? hireDateTo,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 30,
    CancellationToken ct = default)
	{

		var result = await _employeeservice.GetAsync(search, departmentId, isActive, hireDateFrom, hireDateTo, page, pageSize, ct);
		var items = result.Items ?? new List<EmployeeListDto>();
		using var wb = new XLWorkbook();
		var ws = wb.AddWorksheet("Employees");
		var rows = 1;
		ws.Cell(rows, 1).Value = "Id";
		ws.Cell(rows, 2).Value = "First Name";

		ws.Cell(rows, 3).Value = "Last Name";
		ws.Cell(rows, 4).Value = "Email";
		ws.Cell(rows, 5).Value = "Department";
		ws.Cell(rows, 6).Value = "Title";
		ws.Cell(rows, 7).Value = "Gender";
		ws.Cell(rows, 8).Value = "Salary";
		ws.Cell(rows, 9).Value = "Hire Date";
		ws.Cell(rows, 10).Value = "Birth Date";
		ws.Cell(rows, 11).Value = "Active";
        rows++;

		foreach(var x in items)
		{

			ws.Cell(rows, 1).Value = x.Id;
            ws.Cell(rows, 2).Value = x.FirstName;
            ws.Cell(rows, 3).Value = x.LastName;
            ws.Cell(rows, 4).Value = x.Email;
            ws.Cell(rows, 5).Value = x.DepartmentName;
            ws.Cell(rows, 6).Value = x.EmpTitle.ToString(); //enum string çevirme
            ws.Cell(rows, 7).Value = x.Gender.ToString(); //enum string çevirme
            ws.Cell(rows, 8).Value = x.Salary;
            ws.Cell(rows, 9).Value = x.HireDate;
            ws.Cell(rows, 10).Value = x.BirthDate;
            ws.Cell(rows, 11).Value = x.IsActive;
			rows++;
           
        }
		ws.Columns().AdjustToContents();
		using var ms = new MemoryStream();
		wb.SaveAs(ms);
        return File(ms.ToArray(),
       "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
       $"employees_{DateTime.UtcNow:yyyyMMdd_HHmm}.xlsx");
    }
    [HttpGet("{id:int}/files")]
    public Task<List<EmployeeFileItem>> ListFiles(int id, CancellationToken ct)
    => _files.ListAsync(id, ct);

    [HttpPost("{id:int}/files")]
    public async Task<ActionResult<EmployeeFileItem>> UploadFile(int id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("Empty file");
        await using var s = file.OpenReadStream();
        var item = await _files.SaveAsync(id, file.FileName, s, ct);
        return Ok(item);
    }

    [HttpDelete("{id:int}/files/{fileName}")]
    public async Task<IActionResult> DeleteFile(int id, string fileName, CancellationToken ct)
        => await _files.DeleteAsync(id, fileName, ct) ? NoContent() : NotFound();

}


