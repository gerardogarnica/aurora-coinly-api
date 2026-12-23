using Aurora.Coinly.Application.Categories.LoadCatalog;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class LoadCategoryCatalog : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "categories/catalog",
            async (
                ICommandHandler<LoadCategoryCatalogCommand> handler,
                CancellationToken cancellationToken) =>
            {
                Result result = await handler.Handle(new LoadCategoryCatalogCommand(), cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, null),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("LoadCategoryCatalog")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
