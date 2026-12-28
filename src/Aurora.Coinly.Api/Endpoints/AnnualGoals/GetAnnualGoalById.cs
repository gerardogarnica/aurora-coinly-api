using Aurora.Coinly.Application.AnnualGoals.GetById;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class GetAnnualGoalById : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "annualgoals/{id}",
            async (
                Guid id,
                [FromQuery(Name = "year")] int year,
                IQueryHandler<GetAnnualGoalByIdQuery, AnnualGoalResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetAnnualGoalByIdQuery(id, year);

                Result<AnnualGoalResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetAnnualGoalById")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<AnnualGoalResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
