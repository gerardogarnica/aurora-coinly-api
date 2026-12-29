using Aurora.Coinly.Application.Categories.Create;
using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class CreateCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "categories",
            async (
                [FromBody] CreateCategoryRequest request,
                ICommandHandler<CreateCategoryCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateCategoryCommand(
                    request.Name,
                    request.Type,
                    request.Icon,
                    request.Color,
                    request.Notes,
                    [.. (request.Subcategories ?? []).Select(x => new NewSubcategory(x?.Name ?? string.Empty, x?.BudgetType))]);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateCategory")
            .WithTags(EndpointTags.Categories)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateCategoryRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        TransactionType Type,
        string Icon,
        string Color,
        string? Notes,
        IReadOnlyCollection<NewSubcategoryRequest?>? Subcategories);

    internal sealed record NewSubcategoryRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        BudgetType? BudgetType);
}
