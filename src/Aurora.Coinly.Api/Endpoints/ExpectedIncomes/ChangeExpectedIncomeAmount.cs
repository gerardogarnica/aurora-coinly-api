using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class ChangeExpectedIncomeAmount : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "expectedincomes/{id}/amount",
            async (
                Guid id,
                [FromBody] ChangeExpectedIncomeAmountRequest request,
                ICommandHandler<ChangeExpectedIncomeAmountCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ChangeExpectedIncomeAmountCommand(id, request.Amount, request.FromMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ChangeExpectedIncomeAmount")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record ChangeExpectedIncomeAmountRequest(
        decimal Amount,
        DateOnly FromMonth);
}
