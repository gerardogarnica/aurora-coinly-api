using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class GetSavingsContributions : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "contributions",
            async (
                [FromQuery(Name = "month")] DateOnly month,
                IQueryHandler<GetSavingsContributionListQuery, MonthlyContributionsResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetSavingsContributionListQuery(month);

                Result<MonthlyContributionsResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetSavingsContributions")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces<MonthlyContributionsResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
