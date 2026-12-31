using Aurora.Coinly.Application.ExpectedIncomes.Discard;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class DiscardExpectedIncome : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
            "expectedincomes/{id}",
            async (
                Guid id,
                ICommandHandler<DiscardExpectedIncomeCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new DiscardExpectedIncomeCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("DiscardExpectedIncome")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
