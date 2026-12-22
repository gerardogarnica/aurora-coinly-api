using Aurora.Coinly.Application.Categories;
using Aurora.Coinly.Application.Categories.GetList;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class GetCategories : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "categories",
            async (
                [FromQuery(Name = "type")] TransactionType? type,
                IQueryHandler<GetCategoryListQuery, IReadOnlyCollection<CategoryModel>> handler,
                CancellationToken cancellationToken,
                [FromQuery(Name = "archived")] bool showArchived = false) =>
            {
                var query = new GetCategoryListQuery(type, showArchived);

                Result<IReadOnlyCollection<CategoryModel>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetCategories")
            .WithTags(EndpointTags.Categories)
            .Produces<IReadOnlyCollection<CategoryModel>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
