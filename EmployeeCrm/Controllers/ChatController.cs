using EmployeeCrm.Services.Abstract;
using EmployeeCrm.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;


namespace EmployeeCrm.Controllers
{
    [ApiController]
    [Route("api/v1/chat")]

    public class ChatController : ControllerBase
    {
        private readonly IChatService _chat;
        public ChatController(IChatService chat) 
        {
            _chat = chat; 
        }

        [HttpPost]
        public async Task<ActionResult<ChatResponse>> Post([FromBody] ChatRequest request, CancellationToken ct)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            var resp = await _chat.AskAsync(request, ct);
            return Ok(resp);
        }
    }
}


