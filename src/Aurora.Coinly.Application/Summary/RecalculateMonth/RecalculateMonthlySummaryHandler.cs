namespace Aurora.Coinly.Application.Summary.RecalculateMonth;

// Adds up again the months a transaction touched. Running it again, or in other order, gives the same result
internal sealed class RecalculateMonthlySummaryHandler(
    ICoinlyDbContext dbContext) : ICommandHandler<RecalculateMonthlySummaryCommand>
{
    public async Task<Result> Handle(
        RecalculateMonthlySummaryCommand command,
        CancellationToken cancellationToken)
    {
        // Get transaction
        Transaction? transaction = await dbContext
            .Transactions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == command.TransactionId, cancellationToken);

        if (transaction is null)
        {
            return Result.Fail(TransactionErrors.NotFound);
        }

        // Get the first day of the month it counts in now and of the one it counted in before
        DateOnly?[] paymentDates =
        [
            command.PreviousPaymentDate,
            transaction.IsPaid ? transaction.PaymentDate : null
        ];

        IEnumerable<IGrouping<int, DateOnly>> monthsByYear = paymentDates
            .OfType<DateOnly>()
            .Select(x => new DateOnly(x.Year, x.Month, 1))
            .Distinct()
            .GroupBy(x => x.Year);

        foreach (IGrouping<int, DateOnly> months in monthsByYear)
        {
            await RecalculateYear(transaction.UserId, months.Key, [.. months], cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }

    private async Task RecalculateYear(
        Guid userId,
        int year,
        List<DateOnly> months,
        CancellationToken cancellationToken)
    {
        List<MonthlySummary> summaries = await dbContext
            .MonthlySummaries
            .Where(x => x.UserId == userId && x.Year == year)
            .ToListAsync(cancellationToken);

        foreach (DateOnly month in months)
        {
            List<MonthTotal> totals = await GetMonthTotals(userId, month, cancellationToken);

            // A currency used for the first time in the year gets its twelve months
            foreach (string currencyCode in totals.Select(x => x.Currency.Code).Distinct())
            {
                if (!summaries.Exists(x => x.CurrencyCode == currencyCode))
                {
                    IList<MonthlySummary> newSummaries = MonthlySummary.Create(userId, year, currencyCode);
                    dbContext.MonthlySummaries.AddRange(newSummaries);
                    summaries.AddRange(newSummaries);
                }
            }

            foreach (MonthlySummary summary in summaries.Where(x => x.Month == month.Month))
            {
                summary.SetTotals(
                    GetTotal(totals, summary.CurrencyCode, TransactionType.Income),
                    GetTotal(totals, summary.CurrencyCode, TransactionType.Expense));
            }
        }
    }

    private async Task<List<MonthTotal>> GetMonthTotals(
        Guid userId,
        DateOnly month,
        CancellationToken cancellationToken)
    {
        DateOnly nextMonth = month.AddMonths(1);

        return await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.Status == TransactionStatus.Paid &&
                x.PaymentDate >= month &&
                x.PaymentDate < nextMonth)
            .GroupBy(x => new { x.Amount.Currency, x.Subcategory.Category.Type })
            .Select(g => new MonthTotal(g.Key.Currency, g.Key.Type, g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);
    }

    private static decimal GetTotal(List<MonthTotal> totals, string currencyCode, TransactionType type) =>
        totals.Find(x => x.Currency.Code == currencyCode && x.Type == type)?.Amount ?? 0;

    private sealed record MonthTotal(Currency Currency, TransactionType Type, decimal Amount);
}
