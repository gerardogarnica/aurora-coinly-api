using Aurora.Coinly.Application.MonthlyPlan.Get;

namespace Aurora.Coinly.Api.Endpoints.MonthlyPlan;

public sealed class GetMonthlyPlan : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "plan",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetMonthlyPlanQuery, MonthlyPlanResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetMonthlyPlanQuery(month);

                Result<MonthlyPlanResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetMonthlyPlan")
            .WithTags(EndpointTags.MonthlyPlan)
            .Produces<MonthlyPlanResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
