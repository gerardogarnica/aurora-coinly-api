using Aurora.Coinly.Application.Budgets.Discard;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class DiscardBudget : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "budgets/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardBudgetCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardBudgetCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardBudget")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
