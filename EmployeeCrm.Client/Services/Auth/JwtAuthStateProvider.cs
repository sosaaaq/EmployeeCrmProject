using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace EmployeeCrm.Client.Services.Auth
{
    public sealed class JwtAuthStateProvider : AuthenticationStateProvider
    {
        private readonly IJSRuntime _js;
        private readonly TimeProvider _timeProvider;

        public JwtAuthStateProvider(IJSRuntime js)
        {
            _js = js;
            _timeProvider = TimeProvider.System;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var token = await _js.InvokeAsync<string>("localStorage.getItem", "auth.token");
            if (string.IsNullOrWhiteSpace(token))
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken? jwt = null;
            try { jwt = handler.ReadJwtToken(token); } catch { }
            if (jwt is null)
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (jwt!.ValidTo <= now)
            {
                await _js.InvokeVoidAsync("localStorage.removeItem", "auth.token");
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }

            var claims = new List<Claim>(jwt!.Claims);
            var id = new ClaimsIdentity(claims, "jwt");
            return new AuthenticationState(new ClaimsPrincipal(id));
        }

        public async Task SetTokenAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                await _js.InvokeVoidAsync("localStorage.removeItem", "auth.token");
            else
                await _js.InvokeVoidAsync("localStorage.setItem", "auth.token", token);

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }
}


