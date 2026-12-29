namespace Aurora.Coinly.Application.Dashboard.Get;

// Nothing here is stored: every figure is added up again from the wallets and the transactions
internal sealed class GetDashboardHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetDashboardQuery, DashboardResponse>
{
    public async Task<Result<DashboardResponse>> Handle(
        GetDashboardQuery query,
        CancellationToken cancellationToken)
    {
        DateOnly today = query.Today ?? dateTimeService.Today;

        List<Wallet> wallets = await GetWalletsAsync(cancellationToken);
        List<CreditPayment> creditPayments = await GetCreditPaymentsAsync(cancellationToken);

        return new DashboardResponse(
            today,
            MapCurrencies(wallets, creditPayments),
            [.. wallets.Select(MapWallet)]);
    }

    private async Task<List<Wallet>> GetWalletsAsync(CancellationToken cancellationToken) => await dbContext
        .Wallets
        .AsNoTracking()
        .Where(x => x.UserId == userContext.UserId && !x.IsArchived)
        .OrderBy(x => x.Name)
        .ToListAsync(cancellationToken);

    // Everything owed on credit, whenever it is due: only credit expenses can be pending
    private async Task<List<CreditPayment>> GetCreditPaymentsAsync(CancellationToken cancellationToken) => await dbContext
        .Transactions
        .AsNoTracking()
        .Where(x => x.UserId == userContext.UserId && x.Status == TransactionStatus.Pending)
        .GroupBy(x => new { x.PaymentMethodId, x.PaymentMethod!.Name, x.MaxPaymentDate, x.Amount.Currency })
        .Select(g => new CreditPayment(
            g.Key.PaymentMethodId!.Value,
            g.Key.Name,
            g.Key.MaxPaymentDate,
            g.Key.Currency,
            g.Sum(x => x.Amount.Amount)))
        .ToListAsync(cancellationToken);

    private static List<DashboardCurrencyResponse> MapCurrencies(
        List<Wallet> wallets,
        List<CreditPayment> creditPayments)
    {
        IEnumerable<Currency> currencies = wallets
            .Select(x => x.Balance.Currency)
            .Concat(creditPayments.Select(x => x.Currency))
            .Distinct()
            .OrderBy(x => x.Code);

        return [.. currencies.Select(currency => MapCurrency(
            currency,
            [.. wallets.Where(x => x.Balance.Currency == currency)],
            [.. creditPayments.Where(x => x.Currency == currency)]))];
    }

    private static DashboardCurrencyResponse MapCurrency(
        Currency currency,
        List<Wallet> wallets,
        List<CreditPayment> creditPayments)
    {
        decimal balance = wallets.Where(x => x.Type is WalletType.Daily).Sum(x => x.Balance.Amount);
        decimal saved = wallets.Where(x => x.Type is WalletType.Savings).Sum(x => x.Balance.Amount);
        decimal owed = creditPayments.Sum(x => x.Amount);

        return new DashboardCurrencyResponse(
            currency.Code,
            balance,
            owed,
            balance - owed,
            saved,
            [.. creditPayments
                .GroupBy(x => (x.PaymentMethodId, x.PaymentMethodName))
                .Select(g => new DashboardDebtResponse(
                    g.Key.PaymentMethodId,
                    g.Key.PaymentMethodName,
                    g.Sum(x => x.Amount)))
                .OrderByDescending(x => x.Amount)
                .ThenBy(x => x.Name)]);
    }

    private static DashboardWalletResponse MapWallet(Wallet wallet) => new(
        wallet.Id,
        wallet.Name,
        wallet.Balance.Currency.Code,
        wallet.Balance.Amount,
        wallet.Type,
        wallet.Purpose,
        wallet.Icon,
        wallet.Color);

    // What is owed on one credit method, due on one date
    private sealed record CreditPayment(
        Guid PaymentMethodId,
        string PaymentMethodName,
        DateOnly DueDate,
        Currency Currency,
        decimal Amount);
}
