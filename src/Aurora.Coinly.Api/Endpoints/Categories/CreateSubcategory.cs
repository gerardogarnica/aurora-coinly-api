using Aurora.Coinly.Application.Categories.CreateSubcategory;
using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class CreateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "categories/{id}/subcategories",
            async (
                Guid id,
                [FromBody] CreateSubcategoryRequest request,
                ICommandHandler<CreateSubcategoryCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateSubcategoryCommand(id, request.Name, request.BudgetType);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateSubcategoryRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        BudgetType? BudgetType);
}
