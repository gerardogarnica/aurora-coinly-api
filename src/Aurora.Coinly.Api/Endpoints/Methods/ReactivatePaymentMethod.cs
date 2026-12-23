using Aurora.Coinly.Application.Methods.Reactivate;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class ReactivatePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "methods/{id}/reactivate",
            async (
                Guid id,
                [FromBody] ReactivatePaymentMethodRequest? request,
                ICommandHandler<ReactivatePaymentMethodCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivatePaymentMethodCommand(id, request?.WalletId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivatePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    // The body is optional: it is only needed to give the method another wallet
    internal sealed record ReactivatePaymentMethodRequest(Guid? WalletId);
}
