using Aurora.Coinly.Application.Wallets.Update;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class UpdateWallet : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "wallets/{id}",
            async (
                Guid id,
                [FromBody] UpdateWalletRequest request,
                ICommandHandler<UpdateWalletCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateWalletCommand(
                    id,
                    request.Name,
                    request.Purpose,
                    request.AllowNegative,
                    request.Icon,
                    request.Color,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateWallet")
            .WithTags(EndpointTags.Wallets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateWalletRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        SavingsPurpose? Purpose,
        bool AllowNegative,
        string Icon,
        string Color,
        string? Notes);
}