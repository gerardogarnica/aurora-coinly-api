using Aurora.Coinly.Application.Categories.Reactivate;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ReactivateCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/reactivate",
            async (
                Guid id,
                ICommandHandler<ReactivateCategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivateCategoryCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivateCategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
