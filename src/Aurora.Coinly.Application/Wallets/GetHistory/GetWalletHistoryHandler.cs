namespace Aurora.Coinly.Application.Wallets.GetHistory;

internal sealed class GetWalletHistoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetWalletHistoryQuery, IReadOnlyCollection<WalletOperationResponse>>
{
    public async Task<Result<IReadOnlyCollection<WalletOperationResponse>>> Handle(
        GetWalletHistoryQuery query,
        CancellationToken cancellationToken)
    {
        // Check that the wallet belongs to the user
        bool existsWallet = await dbContext
            .Wallets
            .AnyAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (!existsWallet)
        {
            return Result.Fail<IReadOnlyCollection<WalletOperationResponse>>(WalletErrors.NotFound);
        }

        Result<DateRange> dateRangeResult = DateRange.Create(query.DateFrom, query.DateTo);
        if (!dateRangeResult.IsSuccessful)
        {
            return Result.Fail<IReadOnlyCollection<WalletOperationResponse>>(dateRangeResult.Error);
        }

        DateRange dateRange = dateRangeResult.Value;

        // Get the operations of the period
        List<WalletOperationResponse> operations = await dbContext
            .WalletHistories
            .AsNoTracking()
            .Where(x => x.WalletId == query.Id && x.Date >= dateRange.Start && x.Date <= dateRange.End)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.CreatedOnUtc)
            .Select(x => new WalletOperationResponse(
                x.Id,
                x.Type,
                x.Description,
                x.Date,
                x.Amount.Amount,
                x.TransactionId,
                x.CounterpartWallet == null
                    ? null
                    : new WalletOperationCounterpartResponse(x.CounterpartWallet.Id, x.CounterpartWallet.Name)))
            .ToListAsync(cancellationToken);

        return operations;
    }
}
