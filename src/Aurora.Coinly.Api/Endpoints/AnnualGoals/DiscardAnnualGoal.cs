using Aurora.Coinly.Application.AnnualGoals.Discard;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class DiscardAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "annualgoals/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardAnnualGoalCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardAnnualGoalCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
