using Aurora.Coinly.Application.Transactions.Plan;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class PlanTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "transactions/planned",
            async (
                [FromBody] PlanTransactionRequest request,
                ICommandHandler<PlanTransactionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new PlanTransactionCommand(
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
            .WithName("PlanTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record PlanTransactionRequest(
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
