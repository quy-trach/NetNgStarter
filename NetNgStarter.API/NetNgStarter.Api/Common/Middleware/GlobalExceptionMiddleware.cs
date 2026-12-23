using System.Net;
using System.Text.Json;

namespace NetNgStarter.Api.Common.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug(
                "Request cancelled by client: {Method} {Path} [TraceId: {TraceId}]",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499; // Client Closed Request
            }
        }
        catch (Exception ex)
        {
            var traceId = context.TraceIdentifier;
            var user = context.User?.Identity?.Name ?? "anonymous";

            logger.LogError(
                ex,
                "Unhandled exception on {Method} {Path} by {User} [TraceId: {TraceId}]",
                context.Request.Method,
                context.Request.Path,
                user,
                traceId);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json; charset=utf-8";

            var payload = new
            {
                statusCode = (int)HttpStatusCode.InternalServerError,
                error = "common.errors.serverError",
                message = environment.IsDevelopment()
                    ? ex.Message
                    : "An unexpected internal server error occurred.",
                traceId
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
        }
    }
}
