using Aurora.Coinly.Application.Transactions.Create;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class CreateTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "transactions",
            async (
                [FromBody] CreateTransactionRequest request,
                ICommandHandler<CreateTransactionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateTransactionCommand(
                    request.Type,
                    request.SubcategoryId,
                    request.PaymentMethodId,
                    request.WalletId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateTransactionRequest(
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        TransactionType? Type,
        Guid SubcategoryId,
        Guid? PaymentMethodId,
        Guid? WalletId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes);
}
