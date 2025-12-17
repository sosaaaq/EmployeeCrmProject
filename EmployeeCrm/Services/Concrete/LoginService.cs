using System.Security.Claims;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using EmployeeCrm.Data;
using Microsoft.EntityFrameworkCore;
using EmployeeCrm.Services.Abstract;

namespace EmployeeCrm.Services.Concrete
{
    public sealed class LoginService : ILoginService
    {
        private readonly IConfiguration _cfg;
        private readonly AppDbContext _db;
        public LoginService(IConfiguration cfg, AppDbContext db)
        {
            _cfg = cfg;
            _db = db;
        }

        public async Task<string?> LoginAsync(string username, string password, CancellationToken ct = default)
        {
            var inputUser = NormalizeUserName(username);
            var inputPass = password?.Trim() ?? string.Empty;
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inputPass)));

            var user = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.IsActive && u.UserName.ToLower() == inputUser && u.PasswordHash == hash, ct);
            if (user is null) return null;

            var key = _cfg["Auth:Jwt:Key"]!;
            var issuer = _cfg["Auth:Jwt:Issuer"]!;
            var audience = _cfg["Auth:Jwt:Audience"]!;
            var expire = int.TryParse(_cfg["Auth:Jwt:ExpireMinutes"], out var m) ? m : 120;

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Role, user.Role)
            };
            var token = new JwtSecurityToken(issuer, audience, claims,
                expires: DateTime.UtcNow.AddMinutes(expire), signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string NormalizeUserName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var normalized = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);
            foreach (var ch in normalized)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (category != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(ch);
                }
            }
            return builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
    }
}