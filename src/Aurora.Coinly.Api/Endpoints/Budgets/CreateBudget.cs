using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class CreateBudget : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "budgets",
            async (
                [FromBody] CreateBudgetRequest request,
                ICommandHandler<CreateBudgetCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateBudgetCommand(
                    request.SubcategoryId,
                    request.CurrencyCode,
                    request.Amount,
                    request.StartMonth,
                    request.LastMonth);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateBudget")
            .WithTags(EndpointTags.Budgets)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateBudgetRequest(
        Guid SubcategoryId,
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
