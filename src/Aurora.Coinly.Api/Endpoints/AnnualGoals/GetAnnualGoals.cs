using Aurora.Coinly.Application.AnnualGoals.GetList;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class GetAnnualGoals : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "annualgoals",
            async (
                [FromQuery(Name = "year")] int year,
                IQueryHandler<GetAnnualGoalListQuery, IReadOnlyCollection<AnnualGoalSummaryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetAnnualGoalListQuery(year);

                Result<IReadOnlyCollection<AnnualGoalSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetAnnualGoals")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<IReadOnlyCollection<AnnualGoalSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
