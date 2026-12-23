using Aurora.Coinly.Application.Methods.Create;
using Aurora.Coinly.Domain.Methods;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class CreatePaymentMethod : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "methods",
            async (
                [FromBody] CreatePaymentMethodRequest request,
                ICommandHandler<CreatePaymentMethodCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreatePaymentMethodCommand(
                    request.Name,
                    request.IsDefault,
                    request.Type,
                    request.WalletId,
                    request.StatementCutoffDay,
                    request.SuggestedPaymentDay,
                    request.Notes);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreatePaymentMethod")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreatePaymentMethodRequest(
        string Name,
        bool IsDefault,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        PaymentMethodType? Type,
        Guid? WalletId,
        int? StatementCutoffDay,
        int? SuggestedPaymentDay,
        string? Notes);
}