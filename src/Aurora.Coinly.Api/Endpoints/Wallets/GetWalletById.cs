using Aurora.Coinly.Application.Wallets.GetById;

namespace Aurora.Coinly.Api.Endpoints.Wallets;

public sealed class GetWalletById : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "wallets/{id}",
            async (
                Guid id,
                IQueryHandler<GetWalletByIdQuery, WalletResponse> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetWalletByIdQuery(id);

                Result<WalletResponse> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetWalletById")
            .WithTags(EndpointTags.Wallets)
            .Produces<WalletResponse>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}