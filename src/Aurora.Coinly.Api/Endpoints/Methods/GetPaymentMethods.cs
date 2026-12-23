using Aurora.Coinly.Application.Methods.GetList;

namespace Aurora.Coinly.Api.Endpoints.Methods;

public sealed class GetPaymentMethods : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "methods",
            async (
                IQueryHandler<GetPaymentMethodListQuery, IReadOnlyCollection<PaymentMethodSummaryResponse>> handler,
                CancellationToken cancellationToken,
                [FromQuery(Name = "archived")] bool showArchived = false) =>
            {
                var query = new GetPaymentMethodListQuery(showArchived);

                Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetPaymentMethods")
            .WithTags(EndpointTags.PaymentMethods)
            .Produces<IReadOnlyCollection<PaymentMethodSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}