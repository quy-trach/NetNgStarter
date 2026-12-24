using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Domain.Accounts;

namespace NetNgStarter.Infrastructure.Data;

public static class DatabaseSeeder
{
    public static async Task MigrateAndSeedAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NetNgStarterDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var configuration = scope.ServiceProvider.GetService<IConfiguration>();
        var environment = scope.ServiceProvider.GetService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        await dbContext.Database.MigrateAsync(cancellationToken);

        var now = DateTime.UtcNow;

        // 1. Seed default roles if missing
        var adminRole = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.RoleCode == "SYSTEM_ADMIN", cancellationToken);

        if (adminRole is null)
        {
            adminRole = new Role
            {
                RoleCode = "SYSTEM_ADMIN",
                RoleName = "System Administrator",
                Description = "Full administrative access to security, accounts, functions, and business modules.",
                IsSystemRole = true,
                IsActive = true,
                DisplayOrder = 1,
                CreatedAt = now
            };
            dbContext.Roles.Add(adminRole);
        }

        if (!await dbContext.Roles.AnyAsync(r => r.RoleCode == "USER", cancellationToken))
        {
            dbContext.Roles.Add(new Role
            {
                RoleCode = "USER",
                RoleName = "Standard User",
                Description = "Default standard user role with granular function permissions.",
                IsSystemRole = false,
                IsActive = true,
                DisplayOrder = 2,
                CreatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 2. Seed core navigation functions (Home + 2. Security -> 2.1 Accounts, 2.2 Functions)
        if (!await dbContext.Functions.AnyAsync(f => f.FunctionCode == "HOME", cancellationToken))
        {
            dbContext.Functions.Add(new Function
            {
                FunctionCode = "HOME",
                NameVi = "1. Trang chủ",
                NameEn = "1. Home",
                FunctionType = "MODULE",
                Route = "/",
                Icon = "grid-1x2",
                DisplayOrder = 1,
                IsSystemFunction = true,
                IsActive = true,
                CreatedAt = now
            });
        }

        var securityModule = await dbContext.Functions
            .FirstOrDefaultAsync(f => f.FunctionCode == "SECURITY", cancellationToken);

        if (securityModule is null)
        {
            securityModule = new Function
            {
                FunctionCode = "SECURITY",
                NameVi = "2. Bảo mật & Hệ thống",
                NameEn = "2. Security & System",
                FunctionType = "MODULE",
                Route = null,
                Icon = "shield-lock",
                DisplayOrder = 2,
                IsSystemFunction = true,
                IsActive = true,
                CreatedAt = now
            };
            dbContext.Functions.Add(securityModule);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await dbContext.Functions.AnyAsync(f => f.FunctionCode == "ADMIN_USERS", cancellationToken))
        {
            dbContext.Functions.Add(new Function
            {
                ParentFunctionId = securityModule.FunctionId,
                FunctionCode = "ADMIN_USERS",
                NameVi = "2.1. Quản lý tài khoản",
                NameEn = "2.1. Account Management",
                FunctionType = "ADMIN",
                Route = "/security/accounts",
                Icon = "people",
                DisplayOrder = 1,
                IsSystemFunction = true,
                IsActive = true,
                CreatedAt = now
            });
        }

        if (!await dbContext.Functions.AnyAsync(f => f.FunctionCode == "ADMIN_FUNCTIONS", cancellationToken))
        {
            dbContext.Functions.Add(new Function
            {
                ParentFunctionId = securityModule.FunctionId,
                FunctionCode = "ADMIN_FUNCTIONS",
                NameVi = "2.2. Danh mục chức năng",
                NameEn = "2.2. Function Catalog",
                FunctionType = "ADMIN",
                Route = "/security/functions",
                Icon = "diagram-3",
                DisplayOrder = 2,
                IsSystemFunction = true,
                IsActive = true,
                CreatedAt = now
            });
        }

        var newlySeededAuditLogsFunction = false;
        var auditLogsFunction = await dbContext.Functions
            .FirstOrDefaultAsync(f => f.FunctionCode == "ADMIN_AUDIT_LOGS", cancellationToken);

        if (auditLogsFunction is null)
        {
            auditLogsFunction = new Function
            {
                ParentFunctionId = securityModule.FunctionId,
                FunctionCode = "ADMIN_AUDIT_LOGS",
                NameVi = "2.3. Nhật ký hệ thống",
                NameEn = "2.3. Audit Logs",
                FunctionType = "ADMIN",
                Route = "/security/audit-logs",
                Icon = "clock-history",
                DisplayOrder = 3,
                IsSystemFunction = true,
                IsActive = true,
                CreatedAt = now
            };
            dbContext.Functions.Add(auditLogsFunction);
            newlySeededAuditLogsFunction = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (newlySeededAuditLogsFunction && await dbContext.AppUsers.AnyAsync(cancellationToken))
        {
            var adminUserIds = await dbContext.UserRoles
                .AsNoTracking()
                .Where(ur => ur.AppUser.IsActive && ur.Role.IsActive && ur.Role.RoleCode == "SYSTEM_ADMIN")
                .Select(ur => ur.AppUserId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var adminUserId in adminUserIds)
            {
                var hasAnyExplicitPermission = await dbContext.UserFunctionPermissions
                    .AnyAsync(p => p.AppUserId == adminUserId, cancellationToken);

                var alreadyHasAuditPermission = await dbContext.UserFunctionPermissions
                    .AnyAsync(
                        p => p.AppUserId == adminUserId && p.FunctionId == auditLogsFunction.FunctionId,
                        cancellationToken);

                if (hasAnyExplicitPermission && !alreadyHasAuditPermission)
                {
                    dbContext.UserFunctionPermissions.Add(new UserFunctionPermission
                    {
                        AppUserId = adminUserId,
                        FunctionId = auditLogsFunction.FunctionId,
                        CanView = true,
                        CanCreate = true,
                        CanUpdate = true,
                        CanDelete = true,
                        CanExport = true,
                        CanExportPdf = true,
                        AssignedAt = now,
                        AssignedByUserId = adminUserId
                    });
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 3. Seed default administrator account if no users exist yet
        if (!await dbContext.AppUsers.AnyAsync(cancellationToken))
        {
            var (initialPassword, passwordSource) = ResolveInitialAdminPassword(configuration, environment);

            var adminUser = new AppUser
            {
                Username = "admin",
                PasswordHash = passwordHashService.Hash(initialPassword),
                DisplayName = "System Administrator",
                IsActive = true,
                CreatedAt = now
            };

            dbContext.AppUsers.Add(adminUser);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.UserRoles.Add(new UserRole
            {
                AppUserId = adminUser.AppUserId,
                RoleId = adminRole.RoleId,
                AssignedAt = now,
                AssignedByUserId = adminUser.AppUserId
            });

            var allFunctions = await dbContext.Functions
                .AsNoTracking()
                .Where(f => f.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var fn in allFunctions)
            {
                dbContext.UserFunctionPermissions.Add(new UserFunctionPermission
                {
                    AppUserId = adminUser.AppUserId,
                    FunctionId = fn.FunctionId,
                    CanView = true,
                    CanCreate = true,
                    CanUpdate = true,
                    CanDelete = true,
                    CanExport = true,
                    CanExportPdf = true,
                    AssignedAt = now,
                    AssignedByUserId = adminUser.AppUserId
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (passwordSource == "configured")
            {
                logger.LogInformation("Seeded default administrator account 'admin' using configured Authentication:SeedAdminPassword.");
            }
            else if (passwordSource == "development")
            {
                logger.LogInformation("Seeded default administrator account 'admin' (development password: Admin@123). Change immediately before deploying.");
            }
            else
            {
                logger.LogWarning(
                    "Authentication:SeedAdminPassword was not configured in a non-development environment. Seeded 'admin' with one-time generated password: {GeneratedPassword} — change immediately after first sign-in.",
                    initialPassword);
            }
        }
    }

    private static (string Password, string Source) ResolveInitialAdminPassword(
        IConfiguration? configuration,
        IHostEnvironment? environment)
    {
        var configured = configuration?["Authentication:SeedAdminPassword"]?.Trim();
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return (configured, "configured");
        }

        if (environment is null || environment.IsDevelopment())
        {
            return ("Admin@123", "development");
        }

        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%&*";
        var generated = RandomNumberGenerator.GetString(alphabet, 20);
        return (generated, "generated");
    }
}
