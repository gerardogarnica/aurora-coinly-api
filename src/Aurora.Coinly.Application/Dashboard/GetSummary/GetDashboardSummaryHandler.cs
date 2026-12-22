namespace Aurora.Coinly.Application.Dashboard.GetSummary;

internal sealed class GetDashboardSummaryHandler(
    ICoinlyDbContextFactory dbContextFactory,
    IUserContext userContext,
    IDateTimeService dateTimeService) : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryModel>
{
    private const string CurrencyCode = "USD";
    private const int MonthsToShow = 12;
    private const int MaxNumberOfCategories = 10;
    private const int MaxNumberOfTransactions = 5;
    private const string OthersName = "Others";

    public async Task<Result<DashboardSummaryModel>> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        // Get the current date
        DateOnly currentDate = dateTimeService.Today;
        DateOnly previousDate = currentDate.AddMonths(-1);

        // Get the current and previous month summaries
        var currentPeriodTask = GetMonthlySummary(currentDate, cancellationToken);
        var previousPeriodTask = GetMonthlySummary(previousDate, cancellationToken);

        // Get the total balance
        var totalBalanceTask = GetCurrentBalance(cancellationToken);

        // Get the last MonthsToShow summaries
        var monthlyTrendsTask = GetMonthlyTrends(cancellationToken);

        // Get expenses by category for the current month
        var categoryExpensesTask = GetExpensesByCategory(currentDate.Year, currentDate.Month, cancellationToken);

        // Get recent transactions
        var recentTransactionsTask = GetRecentTransactions(cancellationToken);

        // Get upcoming pending payments
        var upcomingPaymentsTask = GetUpcomingPendingPayments(cancellationToken);

        // Get wallets
        var walletsTask = GetActiveWallets(cancellationToken);

        // Await all tasks
        await Task.WhenAll(
            currentPeriodTask,
            previousPeriodTask,
            totalBalanceTask,
            monthlyTrendsTask,
            categoryExpensesTask,
            recentTransactionsTask,
            upcomingPaymentsTask,
            walletsTask);

        // Await the results to avoid synchronous blocking
        var currentPeriod = await currentPeriodTask;
        var previousPeriod = await previousPeriodTask;

        // Create and return the dashboard summary model
        DashboardSummaryModel dashboardSummaryModel = new(
            CurrencyCode,
            await totalBalanceTask,
            GetSummaryCard(currentPeriod.TotalIncome, previousPeriod.TotalIncome),
            GetSummaryCard(currentPeriod.TotalExpense, previousPeriod.TotalExpense),
            GetSummaryCard(currentPeriod.Savings, previousPeriod.Savings),
            await monthlyTrendsTask,
            await categoryExpensesTask,
            await recentTransactionsTask,
            await upcomingPaymentsTask,
            await walletsTask);

        return dashboardSummaryModel;
    }

    private async Task<decimal> GetCurrentBalance(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        List<Wallet> wallets = await dbContext
            .Wallets
            .Where(x => x.UserId == userContext.UserId && !x.IsDeleted)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return wallets.Sum(x => x.TotalAmount.Amount);
    }

    private async Task<MonthlySummary> GetMonthlySummary(DateOnly date, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        MonthlySummary summary = await dbContext
            .MonthlySummaries
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.Year == date.Year &&
                x.Month == date.Month &&
                x.CurrencyCode == CurrencyCode)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        return summary
            ?? MonthlySummary
                .Create(userContext.UserId, date.Year, CurrencyCode, decimal.Zero)
                .ToList()
                .Find(x => x.Month == date.Month);
    }

    private SummaryCard GetSummaryCard(decimal currentAmount, decimal previousAmount)
    {
        decimal difference = currentAmount - previousAmount;
        decimal percentageChange = previousAmount == 0 ? 0 : (difference / previousAmount) * 100;
        return new SummaryCard(currentAmount, Math.Round(percentageChange, 2));
    }

    private List<int> GetLastMonths(int year, int month)
    {
        var periods = new List<int>();
        for (int i = MonthsToShow - 1; i >= 0; i--)
        {
            DateOnly date = new DateOnly(year, month, 1).AddMonths(-i);
            periods.Add(date.Year * 100 + date.Month);
        }

        return periods;
    }

    private async Task<List<MonthlyTrend>> GetMonthlyTrends(CancellationToken cancellationToken)
    {
        List<int> periods = GetLastMonths(dateTimeService.UtcNow.Year, dateTimeService.UtcNow.Month);

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext
            .MonthlySummaries
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.CurrencyCode == CurrencyCode &&
                periods.Contains(x.Year * 100 + x.Month))
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .Select(x => new MonthlyTrend(
                x.Year,
                x.Month,
                x.TotalIncome,
                x.TotalExpense,
                x.Savings))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<CategoryExpense>> GetExpensesByCategory(int year, int month, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Sum the month's expenses per subcategory in the database
        var subcategoryAmounts = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.Status != TransactionStatus.Removed &&
                x.Subcategory.Category.Type == TransactionType.Expense &&
                x.TransactionDate.Year == year &&
                x.TransactionDate.Month == month)
            .GroupBy(x => x.SubcategoryId)
            .Select(g => new
            {
                SubcategoryId = g.Key,
                Amount = g.Sum(x => x.Amount.Amount)
            })
            .ToListAsync(cancellationToken);

        if (subcategoryAmounts.Count == 0)
        {
            return [];
        }

        // Read the current category of each subcategory (a moved subcategory counts under its new category)
        List<Guid> subcategoryIds = [.. subcategoryAmounts.Select(x => x.SubcategoryId)];

        List<Subcategory> subcategories = await dbContext
            .Subcategories
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => subcategoryIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        Dictionary<Guid, decimal> amounts = subcategoryAmounts.ToDictionary(x => x.SubcategoryId, x => x.Amount);

        List<CategoryExpense> categories = [.. subcategories
            .GroupBy(x => x.CategoryId)
            .Select(g =>
            {
                Category category = g.First().Category;

                List<SubcategoryExpense> subcategoryExpenses = [.. g
                    .Select(x => new SubcategoryExpense(x.Id, x.Name, amounts[x.Id]))
                    .OrderByDescending(x => x.Amount)];

                return new CategoryExpense(
                    category.Id,
                    category.Name,
                    category.Icon.Value,
                    category.Color.Value,
                    subcategoryExpenses.Sum(x => x.Amount),
                    subcategoryExpenses);
            })
            .OrderByDescending(x => x.Amount)];

        if (categories.Count <= MaxNumberOfCategories)
        {
            return categories;
        }

        List<CategoryExpense> topCategories = [.. categories.Take(MaxNumberOfCategories - 1)];
        decimal othersAmount = categories.Skip(MaxNumberOfCategories - 1).Sum(x => x.Amount);
        topCategories.Add(new CategoryExpense(null, OthersName, null, null, othersAmount, []));

        return topCategories;
    }

    private async Task<List<DashboardTransactionModel>> GetRecentTransactions(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedOnUtc)
            .Take(MaxNumberOfTransactions)
            .Select(x => new DashboardTransactionModel(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentMethod == null ? string.Empty : x.PaymentMethod.Name,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                new DashboardTransactionCategoryModel(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value)))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<DashboardTransactionModel>> GetUpcomingPendingPayments(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && x.Status == TransactionStatus.Pending)
            .OrderBy(x => x.MaxPaymentDate)
            .ThenByDescending(x => x.TransactionDate)
            .Take(MaxNumberOfTransactions)
            .Select(x => new DashboardTransactionModel(
                x.Id,
                x.Description,
                x.TransactionDate,
                x.MaxPaymentDate,
                x.PaymentMethod == null ? string.Empty : x.PaymentMethod.Name,
                x.Amount.Currency.Code,
                x.Amount.Amount,
                x.Subcategory.Category.Type,
                x.Status,
                new DashboardTransactionCategoryModel(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value)))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<DashboardWalletModel>> GetActiveWallets(CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await dbContext
            .Wallets
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && !x.IsDeleted)
            .OrderBy(x => x.Name)
            .Select(x => new DashboardWalletModel(
                x.Id,
                x.Name,
                x.TotalAmount.Currency.Code,
                x.AvailableAmount.Amount,
                x.SavingsAmount.Amount,
                x.TotalAmount.Amount,
                x.Color.Value))
            .ToListAsync(cancellationToken);
    }
}
