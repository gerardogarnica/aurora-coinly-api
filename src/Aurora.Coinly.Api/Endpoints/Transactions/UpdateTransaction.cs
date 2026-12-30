using Aurora.Coinly.Application.Transactions.Update;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class UpdateTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}",
            async (
                Guid id,
                [FromBody] UpdateTransactionRequest request,
                ICommandHandler<UpdateTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateTransactionCommand(
                    id,
                    request.SubcategoryId,
                    request.PaymentMethodId,
                    request.WalletId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateTransactionRequest(
        Guid SubcategoryId,
        Guid? PaymentMethodId,
        Guid? WalletId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes);
}
