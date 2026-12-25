using Aurora.Coinly.Application.Transactions;
using Aurora.Coinly.Application.Transactions.GetList;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Transactions;

public sealed class GetTransactions : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "transactions",
            async (
                [AsParameters] GetTransactionsQueryParameters queryParams,
                IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionSummaryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var query = new GetTransactionListQuery(
                    queryParams.DateFrom,
                    queryParams.DateTo,
                    queryParams.Status,
                    queryParams.CategoryId,
                    queryParams.SubcategoryId,
                    queryParams.PaymentMethodId,
                    queryParams.WalletId,
                    queryParams.Type,
                    queryParams.DateFilterType == TransactionDateFilterType.Payment
                        ? DisplayDateType.PaymentDate
                        : DisplayDateType.TransactionDate,
                    queryParams.Today);

                Result<IReadOnlyCollection<TransactionSummaryResponse>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetTransactions")
            .WithTags(EndpointTags.Transactions)
            .Produces<IReadOnlyCollection<TransactionSummaryResponse>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record GetTransactionsQueryParameters
    {
        [FromQuery(Name = "from")]
        public DateOnly DateFrom { get; set; }

        [FromQuery(Name = "to")]
        public DateOnly DateTo { get; set; }

        [FromQuery(Name = "st")]
        public TransactionStatus? Status { get; set; }

        [FromQuery(Name = "cid")]
        public Guid? CategoryId { get; set; }

        [FromQuery(Name = "sid")]
        public Guid? SubcategoryId { get; set; }

        [FromQuery(Name = "mid")]
        public Guid? PaymentMethodId { get; set; }

        [FromQuery(Name = "wid")]
        public Guid? WalletId { get; set; }

        [FromQuery(Name = "type")]
        public TransactionType? Type { get; set; }

        // Nullable because [AsParameters] ignores a default value and would require it
        [FromQuery(Name = "dt")]
        public TransactionDateFilterType? DateFilterType { get; set; }

        [FromQuery(Name = "today")]
        public DateOnly? Today { get; set; }
    }

    internal enum TransactionDateFilterType
    {
        Transaction = 0,
        Payment = 1
    }
}