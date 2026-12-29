using Aurora.Coinly.Application.Dashboard.Get;

namespace Aurora.Coinly.Api.Endpoints.Dashboard;

public sealed class GetDashboard : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "dashboard",
            async (
                [FromQuery(Name = "today")] DateOnly? today,
                IQueryHandler<GetDashboardQuery, DashboardResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetDashboardQuery(today);

                Result<DashboardResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetDashboard")
            .WithTags(EndpointTags.Dashboard)
            .Produces<DashboardResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}