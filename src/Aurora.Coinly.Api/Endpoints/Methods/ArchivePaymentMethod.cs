using Aurora.Coinly.Application.Methods.Archive;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class ArchivePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "methods/{id}/archive",
            async (
                Guid id,
                ICommandHandler<ArchivePaymentMethodCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchivePaymentMethodCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchivePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
