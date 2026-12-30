using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using System.Text.Json;

namespace Aurora.Coinly.Api.Extensions;

internal static class HealthCheckExtensions
{
    internal const string SelfCheckName = "self";
    internal const string LiveTag = "live";

    internal static WebApplication MapHealthCheckEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(entry => new
                    {
                        name = entry.Key,
                        status = entry.Value.Status.ToString(),
                        description = entry.Value.Description
                    })
                });
                await context.Response.WriteAsync(result);
            }
        })
        .RequireRateLimiting(RateLimitingExtensions.HealthPolicy);

        // Liveness: only answers whether the process responds. It has no rate limit, because a 429
        // would make an orchestrator restart a healthy API, and it uses no database connection.
        app.MapHealthChecks("/alive", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(LiveTag)
        });

        return app;
    }
}
