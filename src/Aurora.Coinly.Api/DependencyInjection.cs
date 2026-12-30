using Aurora.Coinly.Api.Extensions;
using Aurora.Coinly.Api.Middlewares;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Aurora.Coinly.Api;

internal static class DependencyInjection
{
    internal static WebApplicationBuilder AddApiServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new() { Title = "Coinly API", Version = "v1" });
        });

        builder.Services.Configure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        return builder;
    }

    internal static WebApplicationBuilder AddErrorHandling(this WebApplicationBuilder builder)
    {
        builder.Services.AddProblemDetails(cfg =>
        {
            cfg.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);
            };
        });

        // A body that can't be read is a 400 in every environment. By default Development throws, which ends up as a 500
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        return builder;
    }

    internal static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(cfg => cfg
                .AddService(builder.Environment.ApplicationName))
            .WithTracing(cfg => cfg
                .AddHttpClientInstrumentation()
                .AddAspNetCoreInstrumentation()
                .AddNpgsql())
            .WithMetrics(cfg => cfg
                .AddHttpClientInstrumentation()
                .AddAspNetCoreInstrumentation()
                .AddRuntimeInstrumentation());

        builder.Logging.AddOpenTelemetry(cfg =>
        {
            cfg.IncludeScopes = true;
            cfg.IncludeFormattedMessage = true;
        });

        builder.Services.AddOpenTelemetry().UseOtlpExporter();

        return builder;
    }

    internal static WebApplicationBuilder AddHealthCheckServices(this WebApplicationBuilder builder)
    {
        builder.Services
            .AddHealthChecks()
            .AddCheck(
                HealthCheckExtensions.SelfCheckName,
                () => HealthCheckResult.Healthy(),
                [HealthCheckExtensions.LiveTag]);

        return builder;
    }
}
