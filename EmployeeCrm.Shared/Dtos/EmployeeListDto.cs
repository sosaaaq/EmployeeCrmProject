

using System.ComponentModel.DataAnnotations;

namespace EmployeeCrm.Shared.Dtos
{
    public class EmployeeListDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; }
        = string.Empty;
        public string Email { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }

        public string DepartmentName { get; set;} = string.Empty;

        public EmployeeTitle EmpTitle { get; set; }
        public Gender Gender { get; set; }
        [Range(0, double.MaxValue)]
        public decimal Salary { get; set; }

        public DateTime HireDate { get; set; }
        public DateTime? BirthDate { get; set; }

        public bool IsActive { get; set; }

    }
}
