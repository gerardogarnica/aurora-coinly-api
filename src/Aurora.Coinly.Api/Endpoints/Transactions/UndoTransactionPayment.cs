using Aurora.Coinly.Application.Transactions.UndoPayment;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class UndoTransactionPayment : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "transactions/{id}/undopayment",
            async (
                Guid id,
                [FromBody] UndoTransactionPaymentRequest request,
                ICommandHandler<UndoTransactionPaymentCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UndoTransactionPaymentCommand(
                    id,
                    request.UndoneOn);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UndoTransactionPayment")
            .WithTags(EndpointTags.Transactions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UndoTransactionPaymentRequest(DateOnly UndoneOn);
}