using EmployeeCrm.Shared.Dtos;

namespace EmployeeCrm.Services.Abstract
{
    public interface IEmployeeFileService
    {
        Task<List<EmployeeFileItem>> ListAsync(int employeeId, CancellationToken ct = default);
        Task<EmployeeFileItem> SaveAsync(int employeeId, string fileName, Stream content, CancellationToken ct = default);
        Task<bool> DeleteAsync(int employeeId, string fileName, CancellationToken ct = default);
        string GetPublicUrl(int employeeId, string fileName);
  
    }
}
