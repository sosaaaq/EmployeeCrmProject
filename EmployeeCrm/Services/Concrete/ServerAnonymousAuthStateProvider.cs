using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace EmployeeCrm.Services.Concrete
{
    public sealed class ServerAnonymousAuthStateProvider : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
            return Task.FromResult(new AuthenticationState(anonymous));
        }
    }
}


