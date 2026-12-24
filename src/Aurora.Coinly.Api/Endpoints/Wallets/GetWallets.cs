using Aurora.Coinly.Application.Wallets.GetList;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class GetWallets : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "wallets",
            async (
                IQueryHandler<GetWalletListQuery, IReadOnlyCollection<WalletSummaryResponse>> handler,
                CancellationToken cancellationToken,
                [FromQuery(Name = "archived")] bool showArchived = false) =>
            {
                var query = new GetWalletListQuery(showArchived);

                Result<IReadOnlyCollection<WalletSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetWallets")
            .WithTags(EndpointTags.Wallets)
            .Produces<IReadOnlyCollection<WalletSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}