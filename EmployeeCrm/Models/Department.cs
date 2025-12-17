using System.ComponentModel.DataAnnotations;

namespace EmployeeCrm.Models
{
    public class Department
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }  = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
        public ICollection<Employee> Employees { get; set; } = new HashSet<Employee>();
    }
}
