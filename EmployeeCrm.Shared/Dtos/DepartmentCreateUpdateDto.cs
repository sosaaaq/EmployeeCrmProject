using EmployeeCrm.Shared.Dtos;
using System.ComponentModel.DataAnnotations;

namespace EmployeeCrm.Shared.Dtos
{
    public class DepartmentCreateUpdateDto
    {
        [Required, MaxLength(ValidationLenghts.Name)] public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
