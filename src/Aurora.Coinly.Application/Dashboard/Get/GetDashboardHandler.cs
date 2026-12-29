using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.Dashboard.Get;

// Nothing here is stored: every figure is added up again from the wallets and the transactions
internal sealed class GetDashboardHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetDashboardQuery, DashboardResponse>
{
    private const int UpcomingDays = 60;

    public async Task<Result<DashboardResponse>> Handle(
        GetDashboardQuery query,
        CancellationToken cancellationToken)
    {
        DateOnly today = query.Today ?? dateTimeService.Today;

        List<Wallet> wallets = await GetWalletsAsync(cancellationToken);
        List<CreditPayment> creditPayments = await GetCreditPaymentsAsync(cancellationToken);
        List<PlannedTransaction> planned = await GetPlannedAsync(today, cancellationToken);
        List<CategorySpending> spending = await GetSpendingAsync(today, cancellationToken);

        return new DashboardResponse(
            today,
            MapCurrencies(wallets, creditPayments, spending),
            MapUpcoming(today, creditPayments, planned),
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

    // The ones that should have happened already are included: they are still waiting to be confirmed or discarded
    private async Task<List<PlannedTransaction>> GetPlannedAsync(DateOnly today, CancellationToken cancellationToken)
    {
        DateOnly lastDate = today.AddDays(UpcomingDays);

        return await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId &&
                x.Status == TransactionStatus.Planned &&
                x.TransactionDate <= lastDate)
            .Select(x => new PlannedTransaction(
                x.TransactionDate,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                new DashboardPlannedResponse(
                    x.Id,
                    x.Description,
                    x.Subcategory.Category.Type,
                    new DashboardPlannedCategoryResponse(
                        x.Subcategory.Category.Id,
                        x.Subcategory.Category.Name,
                        x.Subcategory.Category.Icon.Value,
                        x.Subcategory.Category.Color.Value))))
            .ToListAsync(cancellationToken);
    }

    // The same purchases that count in the budgets and in the plan of the month
    private async Task<List<CategorySpending>> GetSpendingAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var amounts = await dbContext
            .GetPurchases(userContext.UserId, DateRange.OfMonth(today))
            .GroupBy(x => new { x.Subcategory.CategoryId, x.Amount.Currency })
            .Select(g => new { g.Key.CategoryId, g.Key.Currency, Amount = g.Sum(x => x.Amount.Amount) })
            .ToListAsync(cancellationToken);

        List<Guid> categoryIds = [.. amounts.Select(x => x.CategoryId).Distinct()];

        // Archived ones too: what was spent in them still counts
        List<Category> categories = await dbContext
            .Categories
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && categoryIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        return [.. amounts.Join(
            categories,
            x => x.CategoryId,
            x => x.Id,
            (amount, category) => new CategorySpending(category, amount.Currency, amount.Amount))];
    }

    private static List<DashboardCurrencyResponse> MapCurrencies(
        List<Wallet> wallets,
        List<CreditPayment> creditPayments,
        List<CategorySpending> spending)
    {
        IEnumerable<Currency> currencies = wallets
            .Select(x => x.Balance.Currency)
            .Concat(creditPayments.Select(x => x.Currency))
            .Concat(spending.Select(x => x.Currency))
            .Distinct()
            .OrderBy(x => x.Code);

        return [.. currencies.Select(currency => MapCurrency(
            currency,
            [.. wallets.Where(x => x.Balance.Currency == currency)],
            [.. creditPayments.Where(x => x.Currency == currency)],
            [.. spending.Where(x => x.Currency == currency)]))];
    }

    private static DashboardCurrencyResponse MapCurrency(
        Currency currency,
        List<Wallet> wallets,
        List<CreditPayment> creditPayments,
        List<CategorySpending> spending)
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
                .ThenBy(x => x.Name)],
            spending.Sum(x => x.Amount),
            [.. spending
                .OrderByDescending(x => x.Amount)
                .ThenBy(x => x.Category.Name)
                .Select(x => new DashboardCategorySpendingResponse(
                    x.Category.Id,
                    x.Category.Name,
                    x.Category.Icon,
                    x.Category.Color,
                    x.Amount))]);
    }

    // Ordering by date keeps the previous order of the same date: first the credit payments, then the planned ones
    private static List<DashboardUpcomingResponse> MapUpcoming(
        DateOnly today,
        List<CreditPayment> creditPayments,
        List<PlannedTransaction> planned)
    {
        DateOnly lastDate = today.AddDays(UpcomingDays);

        IEnumerable<DashboardUpcomingResponse> payments = creditPayments
            .Where(x => x.DueDate <= lastDate)
            .GroupBy(x => (x.PaymentMethodId, x.PaymentMethodName, x.DueDate))
            .OrderBy(g => g.Key.PaymentMethodName)
            .ThenBy(g => g.Key.PaymentMethodId)
            .Select(g => new DashboardUpcomingResponse(
                DashboardUpcomingKind.CreditPayment,
                g.Key.DueDate,
                g.Key.DueDate < today,
                [.. g
                    .OrderBy(x => x.Currency.Code)
                    .Select(x => new DashboardAmountResponse(x.Currency.Code, x.Amount))],
                new DashboardPaymentMethodResponse(g.Key.PaymentMethodId, g.Key.PaymentMethodName),
                null));

        IEnumerable<DashboardUpcomingResponse> expected = planned
            .OrderBy(x => x.Transaction.Description)
            .ThenBy(x => x.Transaction.TransactionId)
            .Select(x => new DashboardUpcomingResponse(
                DashboardUpcomingKind.Planned,
                x.Date,
                x.Date < today,
                [new DashboardAmountResponse(x.CurrencyCode, x.Amount)],
                null,
                x.Transaction));

        return [.. payments.Concat(expected).OrderBy(x => x.Date)];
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

    private sealed record PlannedTransaction(
        DateOnly Date,
        string CurrencyCode,
        decimal Amount,
        DashboardPlannedResponse Transaction);

    // What was bought this month in one category and currency
    private sealed record CategorySpending(Category Category, Currency Currency, decimal Amount);
}
