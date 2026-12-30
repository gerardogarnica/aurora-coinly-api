using Aurora.Coinly.Application.Transactions.Confirm;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class ConfirmTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}/confirm",
            async (
                Guid id,
                [FromBody] ConfirmTransactionRequest request,
                ICommandHandler<ConfirmTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ConfirmTransactionCommand(
                    id,
                    request.TransactionDate,
                    request.Amount,
                    request.PaymentMethodId,
                    request.WalletId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ConfirmTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ConfirmTransactionRequest(
        DateOnly TransactionDate,
        decimal Amount,
        Guid? PaymentMethodId,
        Guid? WalletId);
}
