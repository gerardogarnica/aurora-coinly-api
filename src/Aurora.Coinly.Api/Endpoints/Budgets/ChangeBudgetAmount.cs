using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class ChangeBudgetAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "budgets/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeBudgetAmountRequest request,
                ICommandHandler<ChangeBudgetAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeBudgetAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeBudgetAmount")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeBudgetAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
