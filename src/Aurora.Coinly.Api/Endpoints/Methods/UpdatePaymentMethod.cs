using Aurora.Coinly.Application.Methods.Update;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class UpdatePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "methods/{id}",
            async (
                Guid id,
                [FromBody] UpdatePaymentMethodRequest request,
                ICommandHandler<UpdatePaymentMethodCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdatePaymentMethodCommand(
                    id,
                    request.Name,
                    request.WalletId,
                    request.StatementCutoffDay,
                    request.SuggestedPaymentDay,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdatePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdatePaymentMethodRequest(
        string Name,
        Guid? WalletId,
        int? StatementCutoffDay,
        int? SuggestedPaymentDay,
        string? Notes);
}