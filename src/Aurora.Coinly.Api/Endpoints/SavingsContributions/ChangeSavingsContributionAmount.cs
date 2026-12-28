using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class ChangeSavingsContributionAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "contributions/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeSavingsContributionAmountRequest request,
                ICommandHandler<ChangeSavingsContributionAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeSavingsContributionAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeSavingsContributionAmount")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeSavingsContributionAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
