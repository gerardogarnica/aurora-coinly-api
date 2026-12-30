using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class AdjustWalletBalance : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "wallets/{id}/balance",
            async (
                Guid id,
                [FromBody] AdjustWalletBalanceRequest request,
                ICommandHandler<AdjustWalletBalanceCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new AdjustWalletBalanceCommand(
                    id,
                    request.Balance,
                    request.AdjustedOn,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("AdjustWalletBalance")
            .WithTags(EndpointTags.Wallets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record AdjustWalletBalanceRequest(
        decimal Balance,
        DateOnly AdjustedOn,
        string? Notes);
}
