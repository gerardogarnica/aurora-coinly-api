using Aurora.Coinly.Application.AnnualGoals.End;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class EndAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "annualgoals/{id}/end",
            async (
                Guid id,
                ICommandHandler<EndAnnualGoalCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new EndAnnualGoalCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("EndAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
