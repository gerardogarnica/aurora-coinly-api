using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class GetExpectedIncomes : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "expectedincomes",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetExpectedIncomeListQuery, IReadOnlyCollection<ExpectedIncomeSummaryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetExpectedIncomeListQuery(month);

                Result<IReadOnlyCollection<ExpectedIncomeSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetExpectedIncomes")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces<IReadOnlyCollection<ExpectedIncomeSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
