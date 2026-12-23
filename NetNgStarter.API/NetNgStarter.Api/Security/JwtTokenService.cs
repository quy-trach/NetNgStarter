using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Api.Security;

public sealed class JwtTokenService(IConfiguration configuration) : IAccessTokenService
{
    private readonly TimeSpan tokenLifetime = TimeSpan.FromMinutes(
        configuration.GetValue<double?>("Authentication:TokenLifetimeMinutes") ?? 30);

    public (string AccessToken, DateTime ExpiresAtUtc) Create(
        long appUserId,
        string username,
        string displayName)
    {
        var key = configuration["Authentication:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
        {
            throw new InvalidOperationException(
                "Configure Authentication:SigningKey with at least 32 bytes using user-secrets or an environment variable.");
        }

        var issuer = configuration["Authentication:Issuer"]
            ?? throw new InvalidOperationException("Authentication:Issuer is not configured.");
        var audience = configuration["Authentication:Audience"]
            ?? throw new InvalidOperationException("Authentication:Audience is not configured.");
        var expiresAtUtc = DateTime.UtcNow.Add(tokenLifetime);
        var claims = new List<Claim>
        {
            new("account_id", appUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(ClaimTypes.NameIdentifier, appUserId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, username),
            new("display_name", displayName)
        };
        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
