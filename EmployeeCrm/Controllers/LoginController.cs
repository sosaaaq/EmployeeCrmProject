using System.Security.Claims;
using EmployeeCrm.Shared.Dtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Controllers
{
    [ApiController]
    [Route("api/v1/login")]
    public class LoginController :ControllerBase
    {
        private readonly ILoginService _login;
        public LoginController(ILoginService login)
        {
            _login = login;
        }
       
        [HttpPost("login")]
        [IgnoreAntiforgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
        {
            var token = await _login.LoginAsync(req.UserName, req.Password, ct);
            if (token is null) return Unauthorized();
            return Ok(new { token });
        }

        [HttpPost("logout")]
        [Authorize]
        public IActionResult Logout() => NoContent();
        [HttpGet("me")]
        [Authorize]
        public IActionResult Me()
       => User.Identity?.IsAuthenticated == true
          ? Ok(new { user = User.Identity!.Name })
          : Unauthorized();
    }
}
