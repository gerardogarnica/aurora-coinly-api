namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetTransactionListQuery, IReadOnlyCollection<TransactionSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<TransactionSummaryResponse>>> Handle(
        GetTransactionListQuery query,
        CancellationToken cancellationToken)
    {
        Result<DateRange> dateRangeResult = DateRange.Create(query.DateFrom, query.DateTo);
        if (!dateRangeResult.IsSuccessful)
        {
            return Result.Fail<IReadOnlyCollection<TransactionSummaryResponse>>(dateRangeResult.Error);
        }

        DateRange dateRange = dateRangeResult.Value;
        DateOnly today = query.Today ?? dateTimeService.Today;

        // Get transactions
        IQueryable<Transaction> transactionsQuery = dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId);

        transactionsQuery = query.DisplayDateType == DisplayDateType.TransactionDate
            ? transactionsQuery.Where(x => x.TransactionDate >= dateRange.Start && x.TransactionDate <= dateRange.End)
            : transactionsQuery.Where(x => x.PaymentDate >= dateRange.Start && x.PaymentDate <= dateRange.End);

        // Voided transactions are only shown when they are asked for
        transactionsQuery = query.Status is null
            ? transactionsQuery.Where(x => x.Status != TransactionStatus.Voided)
            : transactionsQuery.Where(x => x.Status == query.Status);

        if (query.CategoryId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.Subcategory.CategoryId == query.CategoryId.Value);
        }

        if (query.SubcategoryId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.SubcategoryId == query.SubcategoryId.Value);
        }

        if (query.PaymentMethodId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.PaymentMethodId == query.PaymentMethodId.Value);
        }

        if (query.WalletId is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.WalletId == query.WalletId.Value);
        }

        if (query.Type is not null)
        {
            transactionsQuery = transactionsQuery.Where(x => x.Subcategory.Category.Type == query.Type.Value);
        }

        // Project to responses
        List<TransactionSummaryResponse> transactions = await transactionsQuery
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new TransactionSummaryResponse(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentDate,
                query.DisplayDateType == DisplayDateType.TransactionDate ? x.TransactionDate : x.PaymentDate ?? x.TransactionDate,
                query.DisplayDateType,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                x.Status == TransactionStatus.Paid,
                (x.Status == TransactionStatus.Pending && x.MaxPaymentDate < today) ||
                (x.Status == TransactionStatus.Planned && x.TransactionDate < today),
                new TransactionSummaryCategoryResponse(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value),
                x.PaymentMethod == null
                    ? null
                    : new TransactionSummaryPaymentMethodResponse(
                        x.PaymentMethod.Id,
                        x.PaymentMethod.Name,
                        x.PaymentMethod.Type),
                x.Wallet == null
                    ? null
                    : new TransactionSummaryWalletResponse(
                        x.Wallet.Id,
                        x.Wallet.Name,
                        x.Wallet.Type,
                        x.Wallet.Icon.Value,
                        x.Wallet.Color.Value),
                x.Notes))
            .ToListAsync(cancellationToken);

        return transactions;
    }
}
