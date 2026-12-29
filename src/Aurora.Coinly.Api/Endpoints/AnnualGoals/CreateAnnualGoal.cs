using Aurora.Coinly.Application.AnnualGoals.Create;

namespace Aurora.Coinly.Api.Endpoints.AnnualGoals;

public sealed class CreateAnnualGoal : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "annualgoals",
            async (
                [FromBody] CreateAnnualGoalRequest request,
                ICommandHandler<CreateAnnualGoalCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateAnnualGoalCommand(
                    request.SubcategoryId,
                    request.CurrencyCode,
                    request.Amount,
                    request.StartMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateAnnualGoal")
            .WithTags(EndpointTags.AnnualGoals)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateAnnualGoalRequest(
        Guid SubcategoryId,
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth);
}
