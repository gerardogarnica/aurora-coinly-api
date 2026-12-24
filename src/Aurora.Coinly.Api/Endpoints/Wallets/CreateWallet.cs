using Aurora.Coinly.Application.Wallets.Create;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class CreateWallet : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "wallets",
            async (
                [FromBody] CreateWalletRequest request,
                ICommandHandler<CreateWalletCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateWalletCommand(
                    request.Name,
                    request.CurrencyCode,
                    request.Amount,
                    request.Type,
                    request.Purpose,
                    request.AllowNegative,
                    request.Icon,
                    request.Color,
                    request.Notes,
                    request.OpenedOn);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateWallet")
            .WithTags(EndpointTags.Wallets)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateWalletRequest(
        string Name,
        string CurrencyCode,
        decimal Amount,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        WalletType? Type,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        SavingsPurpose? Purpose,
        bool AllowNegative,
        string Icon,
        string Color,
        string? Notes,
        DateOnly OpenedOn);
}