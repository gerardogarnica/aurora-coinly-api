using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class CreateSavingsContribution : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "contributions",
            async (
                [FromBody] CreateSavingsContributionRequest request,
                ICommandHandler<CreateSavingsContributionCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateSavingsContributionCommand(
                    request.WalletId,
                    request.Amount,
                    request.StartMonth,
                    request.LastMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateSavingsContribution")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateSavingsContributionRequest(
        Guid WalletId,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
