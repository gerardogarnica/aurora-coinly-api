using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.Budgets;

public sealed class SetBudgetLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "budgets/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetBudgetLastMonthRequest request,
                ICommandHandler<SetBudgetLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetBudgetLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetBudgetLastMonth")
            .WithTags(EndpointTags.Budgets)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetBudgetLastMonthRequest(DateOnly? LastMonth);
}
