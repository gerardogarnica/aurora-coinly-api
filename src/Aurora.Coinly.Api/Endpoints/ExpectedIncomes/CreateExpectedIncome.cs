using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Api.Endpoints.ExpectedIncomes;

public sealed class CreateExpectedIncome : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "expectedincomes",
            async (
                [FromBody] CreateExpectedIncomeRequest request,
                ICommandHandler<CreateExpectedIncomeCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateExpectedIncomeCommand(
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
            .WithName("CreateExpectedIncome")
            .WithTags(EndpointTags.ExpectedIncomes)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateExpectedIncomeRequest(
        string CurrencyCode,
        decimal Amount,
        DateOnly StartMonth,
        DateOnly? LastMonth);
}
