using Aurora.Coinly.Api.Extensions;
using Aurora.Coinly.Api.Middlewares;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Aurora.Coinly.Api;

internal static class DependencyInjection
{
    private const string BearerSchemeName = "Bearer";
    private const string BearerScheme = "bearer";
    private const string JwtBearerFormat = "JWT";

    internal static WebApplicationBuilder AddApiServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new() { Title = "Coinly API", Version = "v1" });

            options.AddSecurityDefinition(BearerSchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = BearerScheme,
                BearerFormat = JwtBearerFormat,
                Description = "Access token returned by POST auth/login."
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSchemeName, document)] = []
            });
        });

        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        // Swashbuckle describes the enums with the MVC options, not with the ones above. Without this,
        // the document declares them as numbers although the API sends and receives their names.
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
