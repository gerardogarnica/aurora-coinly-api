using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class SetExpectedIncomeLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "expectedincomes/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetExpectedIncomeLastMonthRequest request,
                ICommandHandler<SetExpectedIncomeLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetExpectedIncomeLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetExpectedIncomeLastMonth")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetExpectedIncomeLastMonthRequest(DateOnly? LastMonth);
}
