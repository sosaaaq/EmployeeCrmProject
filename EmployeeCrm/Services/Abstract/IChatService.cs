using EmployeeCrm.Shared.Dtos;

namespace EmployeeCrm.Services.Abstract
{
    public interface IChatService
    {
        Task<ChatResponse> AskAsync(ChatRequest request, CancellationToken ct = default);
    }
}


