using Aurora.Coinly.Application.Categories.Archive;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ArchiveCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/archive",
            async (
                Guid id,
                ICommandHandler<ArchiveCategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchiveCategoryCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchiveCategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
