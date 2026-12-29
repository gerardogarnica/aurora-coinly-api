using Aurora.Coinly.Application.Budgets.GetList;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class GetBudgets : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "budgets",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetBudgetListQuery, MonthlyBudgetsResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetBudgetListQuery(month);

                Result<MonthlyBudgetsResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetBudgets")
            .WithTags(EndpointTags.Budgets)
            .Produces<MonthlyBudgetsResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
