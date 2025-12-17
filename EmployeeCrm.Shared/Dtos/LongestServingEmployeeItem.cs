using System;

namespace EmployeeCrm.Shared.Dtos
{
    public sealed class LongestServingEmployeeItem
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime HireDate { get; set; }
    }
}

