namespace Aurora.Coinly.Application.SavingsContributions;

// Never stored: every query adds up the wallet history again
internal static class SavingsMovementExtensions
{
    // Only what is new savings: transfers from or to a daily wallet, and incomes that weren't voided. Initial balances,
    // adjustments and transfers between savings wallets don't count
    internal static async Task<List<SavingsMovement>> GetSavingsMovementsAsync(
        this ICoinlyDbContext dbContext,
        Guid userId,
        DateRange dateRange,
        CancellationToken cancellationToken) => await dbContext
            .Wallets
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Type == WalletType.Savings)
            .SelectMany(
                x => x.Operations.Where(o =>
                    o.Date >= dateRange.Start &&
                    o.Date <= dateRange.End &&
                    ((o.Type == WalletHistoryType.Transfer && o.CounterpartWallet!.Type == WalletType.Daily) ||
                    (o.Type == WalletHistoryType.Income && dbContext.Transactions.Any(t =>
                        t.Id == o.TransactionId && t.Status != TransactionStatus.Voided)))),
                (wallet, operation) => new { wallet.Id, wallet.Purpose, operation.Amount.Currency, operation.Amount.Amount })
            .GroupBy(x => new { x.Id, x.Purpose, x.Currency })
            .Select(g => new SavingsMovement(
                g.Key.Id,
                g.Key.Purpose,
                g.Key.Currency,
                g.Sum(x => x.Amount > 0 ? x.Amount : 0),
                g.Sum(x => x.Amount < 0 ? -x.Amount : 0)))
            .ToListAsync(cancellationToken);
}
