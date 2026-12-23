using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Application.Common.Interfaces;
using NetNgStarter.Application.Security.Accounts.Services;
using NetNgStarter.Application.Security.Functions.Services;
using NetNgStarter.Infrastructure.Accounts;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Infrastructure.Common.Services;
using NetNgStarter.Infrastructure.Data;
using NetNgStarter.Infrastructure.Security.Accounts;
using NetNgStarter.Infrastructure.Security.Functions;

namespace NetNgStarter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDatabaseConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        }

        services.AddMemoryCache();
        services.AddSingleton<SecurityCacheService>();
        services.AddDbContext<NetNgStarterDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null)));

        services.AddScoped<IAccountAuthenticationStore, AccountAuthenticationStore>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IAccountManagementStore, AccountManagementStore>();
        services.AddScoped<IFunctionManagementStore, FunctionManagementStore>();
        services.AddScoped<IStorageService, LocalStorageService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<IRefreshTokenService, RefreshTokenService>();
        return services;
    }
}
