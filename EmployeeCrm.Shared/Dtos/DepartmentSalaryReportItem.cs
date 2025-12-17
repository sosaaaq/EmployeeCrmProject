namespace EmployeeCrm.Shared.Dtos
{
    public sealed class DepartmentSalaryReportItem
    {
        public int? DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int EmployeeCount { get; set; }
        public decimal TotalSalary { get; set; }
        public decimal AverageSalary { get; set; }
    }
}

