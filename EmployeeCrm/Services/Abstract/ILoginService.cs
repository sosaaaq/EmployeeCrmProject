using System.Security.Claims;
namespace EmployeeCrm.Services.Abstract
{
    public interface ILoginService
    {
        Task<string?> LoginAsync(string username, string password, CancellationToken ct = default);
    }
}
