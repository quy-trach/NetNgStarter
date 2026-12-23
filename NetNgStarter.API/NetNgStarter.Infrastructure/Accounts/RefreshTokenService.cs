using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Infrastructure.Accounts;

public sealed class RefreshTokenService(IConfiguration configuration) : IRefreshTokenService
{
    private readonly TimeSpan tokenLifetime = TimeSpan.FromDays(
        Math.Max(1, configuration.GetValue<double?>("Authentication:RefreshTokenLifetimeDays") ?? 7));

    public TimeSpan Lifetime => tokenLifetime;

    public string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string ComputeHash(string rawToken)
    {
        var bytes = Encoding.UTF8.GetBytes(rawToken);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
