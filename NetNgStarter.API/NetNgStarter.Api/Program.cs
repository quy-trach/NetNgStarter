using System.IO;
using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using FastEndpoints.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using NetNgStarter.Api.BackgroundServices;
using NetNgStarter.Api.Common.Health;
using NetNgStarter.Api.Common.Middleware;
using NetNgStarter.Api.Common.Serialization;
using NetNgStarter.Api.Security;
using NetNgStarter.Application;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Application.Common.Utilities;
using NetNgStarter.Infrastructure;
using NetNgStarter.Infrastructure.Data;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    var logsDir = Path.Combine(builder.Environment.ContentRootPath, "Logs");
    if (!Directory.Exists(logsDir))
    {
        Directory.CreateDirectory(logsDir);
    }

    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();

        if (!context.Configuration.GetSection("Serilog").Exists())
        {
            configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
                .WriteTo.Console()
                .WriteTo.File(
                    path: Path.Combine(logsDir, "NetNgStarter-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14,
                    fileSizeLimitBytes: 20_971_520,
                    rollOnFileSizeLimit: true,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
        }
    });

    // Ensure wwwroot and uploads directory exist before environment initialization
    var webRoot = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
    if (!Directory.Exists(webRoot))
    {
        Directory.CreateDirectory(webRoot);
    }
    var generalUploadsDir = Path.Combine(webRoot, "uploads", "general");
    if (!Directory.Exists(generalUploadsDir))
    {
        Directory.CreateDirectory(generalUploadsDir);
    }
    builder.Environment.WebRootPath = webRoot;

    builder.Services.AddApplication();
    AsposeUtility.Install();
    builder.Services.AddHostedService<AsposeWarmupHostedService>();
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<BrotliCompressionProvider>();
        options.Providers.Add<GzipCompressionProvider>();
    });
    builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    {
        options.Level = CompressionLevel.Fastest;
    });
    builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    {
        options.Level = CompressionLevel.Fastest;
    });
    builder.Services.AddDatabaseConfiguration(builder.Configuration);
    builder.Services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>("sqlserver", tags: ["db", "ready"]);
    builder.Services.AddSingleton<IAccessTokenService, JwtTokenService>();

    var signingKey = builder.Configuration["Authentication:SigningKey"];
    if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException(
            "Configure Authentication:SigningKey with at least 32 bytes using user-secrets or an environment variable.");
    }

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Authentication:Issuer"],
                ValidateAudience = true,
                ValidAudience = builder.Configuration["Authentication:Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = ClaimTypes.Name
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var accountId = context.Principal?.FindFirstValue("account_id");
                    if (!long.TryParse(accountId, out var appUserId))
                    {
                        context.Fail("The access token does not contain a valid account identifier.");
                        return;
                    }

                    var accountStore = context.HttpContext.RequestServices
                        .GetRequiredService<IAccountAuthenticationStore>();
                    if (!await accountStore.IsActiveUserAsync(
                            appUserId,
                            context.HttpContext.RequestAborted))
                    {
                        context.Fail("The account is inactive.");
                    }
                }
            };
        });

    builder.Services.AddAuthorization(options =>
        options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser()));

    var configuredOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>()?
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(origin => origin.Trim().TrimEnd('/'))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    var allowedOrigins = configuredOrigins is { Length: > 0 }
        ? configuredOrigins
        : ["http://localhost:4200", "http://127.0.0.1:4200"];

    builder.Services.AddCors(options =>
        options.AddPolicy("NetNgStarterSpa", policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()));

    var trustAllProxies = builder.Configuration.GetValue<bool>("Http:TrustAllProxies", false);
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        if (trustAllProxies)
        {
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        }
    });

    builder.Services.ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.SerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
    });
    builder.Services.AddFastEndpoints();
    builder.Services.SwaggerDocument(options =>
    {
        options.AutoTagPathSegmentIndex = 0;
    });

    var app = builder.Build();

    app.UseForwardedHeaders();
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.Use(async (context, next) =>
    {
        context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
        context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
        context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
        context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
        await next();
    });
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";
        options.GetLevel = (httpContext, _, ex) =>
        {
            if (ex is not null || httpContext.Response.StatusCode >= 500)
            {
                return LogEventLevel.Error;
            }

            if (httpContext.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase) ||
                httpContext.Request.Path.StartsWithSegments("/uploads", StringComparison.OrdinalIgnoreCase))
            {
                return LogEventLevel.Debug;
            }

            return httpContext.Response.StatusCode >= 400
                ? LogEventLevel.Warning
                : LogEventLevel.Information;
        };
    });

    if (app.Configuration.GetValue<bool>("Http:EnableHttpsRedirection", true))
    {
        app.UseHttpsRedirection();
    }
    app.UseResponseCompression();
    app.UseCors("NetNgStarterSpa");
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(webRoot),
        RequestPath = "",
        OnPrepareResponse = ctx =>
        {
            if (ctx.Context.Request.Path.StartsWithSegments("/uploads", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
                ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
                if (ctx.File.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Context.Response.Headers.ContentDisposition = "attachment";
                }
            }
        }
    });
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseFastEndpoints(c =>
    {
        c.Serializer.Options.Converters.Add(new UtcDateTimeJsonConverter());
        c.Serializer.Options.Converters.Add(new NullableUtcDateTimeJsonConverter());
    });

    if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
    {
        app.UseSwaggerGen();
        app.MapScalarApiReference();
    }

    await DatabaseSeeder.MigrateAndSeedAsync(app.Services);

    Log.Information("NetNgStarter API starting up ({Environment})...", app.Environment.EnvironmentName);
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "NetNgStarter API terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
