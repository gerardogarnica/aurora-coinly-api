namespace Aurora.Coinly.Application.Budgets;

// Spending counts by purchase date, paid or not. It is never stored: every query adds up the transactions again
internal static class SpendingExtensions
{
    internal static IQueryable<Transaction> GetPurchases(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange) => dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userId &&
                (x.Status == TransactionStatus.Paid || x.Status == TransactionStatus.Pending) &&
                x.TransactionDate >= dateRange.Start &&
                x.TransactionDate <= dateRange.End &&
                x.Subcategory.Category.Type == TransactionType.Expense);

    // The range must be within one year, because it only groups by the month number
    internal static async Task<List<SubcategorySpending>> GetSpendingAsync(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange,
        CancellationToken cancellationToken) => await dbContext
            .GetPurchases(userId, dateRange)
            .GroupBy(x => new { x.SubcategoryId, x.Subcategory.BudgetType, x.Amount.Currency, x.TransactionDate.Month })
            .Select(g => new SubcategorySpending(
                g.Key.SubcategoryId,
                g.Key.BudgetType,
                g.Key.Currency,
                g.Key.Month,
                g.Sum(x => x.Amount.Amount)))
            .ToListAsync(cancellationToken);
}
