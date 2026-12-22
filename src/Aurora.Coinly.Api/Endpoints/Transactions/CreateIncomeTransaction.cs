using Aurora.Coinly.Application.Transactions.CreateIncome;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class CreateIncomeTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "transactions/income",
            async (
                [FromBody] CreateIncomeTransactionRequest request,
                ICommandHandler<CreateIncomeTransactionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateIncomeTransactionCommand(
                    request.SubcategoryId,
                    request.Description,
                    request.TransactionDate,
                    request.CurrencyCode,
                    request.Amount,
                    request.Notes,
                    request.WalletId);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateIncomeTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateIncomeTransactionRequest(
        Guid SubcategoryId,
        string Description,
        DateOnly TransactionDate,
        string CurrencyCode,
        decimal Amount,
        string? Notes,
        Guid WalletId);
}