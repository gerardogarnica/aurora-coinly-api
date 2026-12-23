using Aurora.Coinly.Application.Categories.ReactivateSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ReactivateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/reactivate",
            async (
                Guid id,
                Guid subcategoryId,
                ICommandHandler<ReactivateSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivateSubcategoryCommand(id, subcategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
