using System.ComponentModel.DataAnnotations;

namespace EmployeeCrm.Shared.Dtos
{
    public class ChatRequest
    {
        [Required]
        public string Message { get; set; } = string.Empty;
    }

    public class ChatResponse
    {
        public string Answer { get; set; } = string.Empty;
        public string? Intent { get; set; }
        public Dictionary<string, object>? Data { get; set; }
        public string? Provider { get; set; } // local|gemini|openai
    }
}


