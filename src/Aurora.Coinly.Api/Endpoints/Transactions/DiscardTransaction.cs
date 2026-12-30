using Aurora.Coinly.Application.Transactions.Discard;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class DiscardTransaction : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "transactions/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardTransactionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardTransactionCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardTransaction")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
