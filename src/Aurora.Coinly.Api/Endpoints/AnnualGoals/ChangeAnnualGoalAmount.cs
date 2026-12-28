using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class ChangeAnnualGoalAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "annualgoals/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeAnnualGoalAmountRequest request,
                ICommandHandler<ChangeAnnualGoalAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeAnnualGoalAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeAnnualGoalAmount")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeAnnualGoalAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
