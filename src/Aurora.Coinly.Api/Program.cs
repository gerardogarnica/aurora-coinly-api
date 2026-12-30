using Aurora.Coinly.Api;
using Aurora.Coinly.Api.Endpoints;
using Aurora.Coinly.Api.Extensions;
using Aurora.Coinly.Application;
using Aurora.Coinly.Infrastructure;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder
    .AddApiServices()
    .AddErrorHandling()
    .AddObservability()
    .AddHealthCheckServices()
    .AddCorsServices()
    .AddRateLimitingServices();

builder.Services
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration)
    .AddEndpoints();

var app = builder.Build();

RouteGroupBuilder routeGroup = app.MapGroup("/api/v1/coinly");
app.MapEndpoints(routeGroup);

app.MapHealthCheckEndpoints();

if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "Coinly API";
    });
}

// ValidateOnStart only runs when the host starts, which is after the migrations and the first user.
// Running it here keeps a wrong configuration from touching the database.
app.Services.GetRequiredService<IStartupValidator>().Validate();

if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    await app.ApplyMigrationsAsync();
}

await app.SeedBootstrapUserAsync();

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(CorsExtensions.FrontendPolicy);

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

await app.RunAsync();

// REMARK: Required for functional and integration tests to work.
namespace Aurora.Coinly.Api
{
    public partial class Program;
}