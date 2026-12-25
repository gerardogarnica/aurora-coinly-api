using Aurora.Coinly.Application.Transactions.GetById;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class GetTransactionById : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "transactions/{id}",
            async (
                Guid id,
                [FromQuery(Name = "today")] DateOnly? today,
                IQueryHandler<GetTransactionByIdQuery, TransactionResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetTransactionByIdQuery(id, today);

                Result<TransactionResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetTransactionById")
            .WithTags(EndpointTags.Transactions)
            .Produces<TransactionResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}