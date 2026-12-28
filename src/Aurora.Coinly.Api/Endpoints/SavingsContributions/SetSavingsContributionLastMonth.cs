using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Api.Endpoints.SavingsContributions;

public sealed class SetSavingsContributionLastMonth : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "contributions/{id}/lastmonth",
            async (
                Guid id,
                [FromBody] SetSavingsContributionLastMonthRequest request,
                ICommandHandler<SetSavingsContributionLastMonthCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new SetSavingsContributionLastMonthCommand(id, request.LastMonth);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("SetSavingsContributionLastMonth")
            .WithTags(EndpointTags.SavingsContributions)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record SetSavingsContributionLastMonthRequest(DateOnly? LastMonth);
}
