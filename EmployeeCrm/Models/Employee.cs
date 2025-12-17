using System.ComponentModel.DataAnnotations;
using EmployeeCrm.Shared.Dtos;


namespace EmployeeCrm.Models
{
    public class Employee
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Phone]
        public string? Phone { get; set; }
        public int? DepartmentId   { get; set; }
        public Department? Department { get; set; }
        public DateTime HireDate { get; set; }
        public decimal Salary { get; set; }
        public bool IsActive { get; set; }
        public EmployeeTitle EmpTitle { get; set; } = EmployeeTitle.Unknown;
        public Gender Gender { get; set; } = Gender.Unknown;       
        public DateTime? BirthDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
