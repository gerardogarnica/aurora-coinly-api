using Aurora.Coinly.Application.SavingsContributions.Discard;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class DiscardSavingsContribution : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "contributions/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardSavingsContributionCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardSavingsContributionCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardSavingsContribution")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
