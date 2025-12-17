using System.ComponentModel.DataAnnotations;

namespace EmployeeCrm.Shared.Dtos
{
	public class EmployeeDetailItem
	{
        public int Id { get; set; }
        [Required, MaxLength(ValidationLenghts.Name)] public string FirstName { get; set; } = string.Empty;
        [Required, MaxLength(ValidationLenghts.Name)] public string LastName { get; set; } = string.Empty;
        [Required, EmailAddress, MaxLength(ValidationLenghts.Email)] public string Email { get; set; } = string.Empty;
        [MaxLength(ValidationLenghts.Phone)] public string? Phone { get; set; }
        [Required] public EmployeeTitle EmpTitle { get; set; } = EmployeeTitle.Unknown;
        [Required] public Gender Gender { get; set; }
        public DateTime? BirthDate { get; set; }
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        [Required] public DateTime? HireDate { get; set; }
        [Range(0, double.MaxValue)] public decimal Salary { get; set; }
        public bool IsActive { get; set; } = true;

        public List<EmployeeFileItem> Files { get; set; } = new();
    }
}


