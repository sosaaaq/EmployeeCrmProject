namespace EmployeeCrm.Shared.Dtos
{
    public sealed class AttritionReport
    {
        public int TotalEmployees { get; set; }
        public int ActiveEmployees { get; set; }
        public int InactiveEmployees { get; set; }
        public decimal AttritionRate { get; set; }
    }
}

