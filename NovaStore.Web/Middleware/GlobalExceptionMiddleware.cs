using Microsoft.Extensions.Diagnostics.HealthChecks;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Web.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path} (TraceId: {TraceId})",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);

            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var acceptsJson = context.Request.Headers.Accept
                .Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase)) ||
                context.Request.Path.StartsWithSegments("/payment/paypal") ||
                context.Request.Path.StartsWithSegments("/newsletter") ||
                context.Request.Path.StartsWithSegments("/chat");

            if (acceptsJson)
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(new
                {
                    isSuccess = false,
                    message = "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
                    traceId = context.TraceIdentifier
                });
                return;
            }

            if (context.Request.Path.StartsWithSegments("/Error", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.ContentType = "text/plain; charset=utf-8";
                await context.Response.WriteAsync("Đã xảy ra lỗi hệ thống (500). Vui lòng thử lại sau.");
                return;
            }

            context.Response.Redirect("/Error/500");
        }
    }
}

public class DatabaseHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NovaStoreDbContext>();
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database reachable.")
                : HealthCheckResult.Unhealthy("Cannot connect to database.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health check error.", ex);
        }
    }
}
