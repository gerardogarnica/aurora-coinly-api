using Aurora.Coinly.Application.Categories.UpdateSubcategory;
using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class UpdateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}",
            async (
                Guid id,
                Guid subcategoryId,
                [FromBody] UpdateSubcategoryRequest request,
                ICommandHandler<UpdateSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateSubcategoryCommand(id, subcategoryId, request.Name, request.BudgetType);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateSubcategoryRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        BudgetType? BudgetType);
}
