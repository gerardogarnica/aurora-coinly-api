using Aurora.Coinly.Application.Transactions.Void;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class VoidTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}/void",
            async (
                Guid id,
                [FromBody] VoidTransactionRequest request,
                ICommandHandler<VoidTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new VoidTransactionCommand(
                    id,
                    request.VoidedOn);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("VoidTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record VoidTransactionRequest(DateOnly VoidedOn);
}
