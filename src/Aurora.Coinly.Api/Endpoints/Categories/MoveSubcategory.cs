using Aurora.Coinly.Application.Categories.MoveSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class MoveSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/move",
            async (
                Guid id,
                Guid subcategoryId,
                [FromBody] MoveSubcategoryRequest request,
                ICommandHandler<MoveSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new MoveSubcategoryCommand(id, subcategoryId, request.TargetCategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("MoveSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record MoveSubcategoryRequest(Guid TargetCategoryId);
}
