using Aurora.Coinly.Application.Categories.ArchiveSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ArchiveSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/archive",
            async (
                Guid id,
                Guid subcategoryId,
                ICommandHandler<ArchiveSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchiveSubcategoryCommand(id, subcategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchiveSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
