using Aurora.Coinly.Application.MonthlyPlan.Get;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Budgets;
using Aurora.Coinly.Application.UnitTests.ExpectedIncomes;
using Aurora.Coinly.Application.UnitTests.SavingsContributions;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.MonthlyPlan.Get;

public sealed class GetMonthlyPlanHandlerTests
{
    private static readonly Guid UserId = BudgetCommandData.UserId;
    private static readonly DateOnly March = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly Subcategory _internet = BudgetCommandData.GetSubcategory(UserId, BudgetType.Fixed, "Internet");
    private readonly Subcategory _groceries = BudgetCommandData.GetSubcategory(UserId);
    private readonly Subcategory _travel = AnnualGoalCommandData.GetSubcategory(UserId);
    private readonly Wallet _bank = SavingsContributionCommandData.GetWallet(UserId, null, "Banco", 9000m);
    private readonly Wallet _emergency = SavingsContributionCommandData.GetWallet(UserId);
    private readonly Wallet _occasional = SavingsContributionCommandData.GetWallet(UserId, SavingsPurpose.OccasionalExpenses, "Ocasionales");
    private readonly GetMonthlyPlanHandler _handler;

    public GetMonthlyPlanHandlerTests()
    {
        _userContext.UserId.Returns(UserId);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
        _dbContext.Seed(c => c.ExpectedIncomes);
        _dbContext.Seed(c => c.SavingsContributions);
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency, _occasional);
        _handler = new GetMonthlyPlanHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(2500, 200)]
    [InlineData(2000, -300)]
    public async Task Should_ReturnWhatIsLeft_When_ThereIsAnExpectedIncome(int income, int available)
    {
        // Arrange: 800 fixed, 900 variable, 200 for occasional expenses and 400 of savings
        SeedPlan(income);

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Should().ContainSingle().Which;

        // Assert
        plan.Should().Be(new CurrencyPlanResponse(
            "USD",
            new PlannedIncomeResponse(income, 0m),
            new PlannedPartResponse(800m, 0m),
            new PlannedPartResponse(900m, 0m),
            new PlannedPartResponse(200m, 0m),
            new PlannedPartResponse(400m, 0m),
            0m,
            0m,
            available));
    }

    [Fact]
    public async Task Should_ReturnWhatHappenedNextToEachPart()
    {
        // Arrange
        SeedPlan(2500m);
        Transfer(_bank, _occasional, 150m);
        Transfer(_bank, _emergency, 300m);
        Transfer(_emergency, _bank, 50m);
        Subcategory unbudgeted = BudgetCommandData.GetSubcategory(UserId, name: "Tiendas");
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(
                TransactionCommandData.GetSubcategory(UserId, TransactionType.Income),
                March,
                2400m),
            TransactionCommandData.GetPendingExpense(_internet, March, 45m),
            TransactionCommandData.GetPaidTransaction(_groceries, March, 120m),
            TransactionCommandData.GetPendingExpense(_travel, March, 700m),
            TransactionCommandData.GetPendingExpense(unbudgeted, March, 15m),
            TransactionCommandData.GetPlannedTransaction(_groceries, new DateOnly(2026, 3, 20)));

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Single();

        // Assert
        plan.Should().Be(new CurrencyPlanResponse(
            "USD",
            new PlannedIncomeResponse(2500m, 2400m),
            new PlannedPartResponse(800m, 45m),
            new PlannedPartResponse(900m, 120m),
            new PlannedPartResponse(200m, 150m),
            new PlannedPartResponse(400m, 300m),
            15m,
            700m,
            200m));
    }

    [Fact]
    public async Task Should_CountAsSavings_When_WalletHadAContributionBeforeChangingItsPurpose()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(_emergency);
        Transfer(_bank, _emergency, 300m);
        _emergency.Update(
            _emergency.Name,
            SavingsPurpose.OccasionalExpenses,
            false,
            _emergency.Icon,
            _emergency.Color,
            null,
            BudgetCommandData.UtcNow);
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Single();

        // Assert
        plan.Savings.Should().Be(new PlannedPartResponse(400m, 300m));
        plan.OccasionalContributions.Should().Be(new PlannedPartResponse(0m, 0m));
    }

    [Fact]
    public async Task Should_CountAsSavings_When_WalletHasNoContribution()
    {
        // Arrange
        Transfer(_bank, _emergency, 300m);

        // Act
        CurrencyPlanResponse plan = (await GetMonth(3)).Currencies.Should().ContainSingle().Which;

        // Assert
        plan.Savings.Should().Be(new PlannedPartResponse(0m, 300m));
        plan.OccasionalContributions.Should().Be(new PlannedPartResponse(0m, 0m));
    }

    [Fact]
    public async Task Should_ReturnOnePlanPerCurrency_When_ThereAreSeveral()
    {
        // Arrange: no income is expected in euros
        SeedPlan(2500m);
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(_internet, 800m),
            BudgetCommandData.GetBudget(_groceries, 30m, currencyCode: "EUR"));

        // Act
        MonthlyPlanResponse response = await GetMonth(3);

        // Assert
        response.Month.Should().Be(BudgetCommandData.Month(3));
        response.Currencies.Select(x => (x.Currency, x.VariableExpenses.Planned, x.Available)).Should().Equal(
            ("EUR", 30m, null),
            ("USD", 0m, 1100m));
    }

    [Fact]
    public async Task Should_UseTheAmountsInForceThatMonth()
    {
        // Arrange
        SeedPlan(2500m);

        // Act & Assert: only the annual goal existed before March
        (await GetMonth(2)).Currencies.Single().OccasionalContributions.Planned.Should().Be(200m);
        (await GetMonth(2)).Currencies.Single().Available.Should().BeNull();
        (await GetMonth(3, 2028)).Currencies.Single().Available.Should().Be(200m);
        (await GetMonth(3, 2025)).Currencies.Should().BeEmpty();
    }

    private void SeedPlan(decimal income)
    {
        _dbContext.Seed(c => c.ExpectedIncomes, ExpectedIncomeCommandData.GetIncome(UserId, income));
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(_internet, 800m),
            BudgetCommandData.GetBudget(_groceries, 900m));
        _dbContext.Seed(c => c.AnnualGoals, AnnualGoalCommandData.GetAnnualGoal(_travel, 2400m));
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(_emergency));
    }

    private static void Transfer(Wallet from, Wallet to, decimal amount) =>
        from.TransferTo(to, new Money(amount, Currency.Usd), March, BudgetCommandData.UtcNow);

    private async Task<MonthlyPlanResponse> GetMonth(int month, int year = 2026) =>
        (await _handler.Handle(new GetMonthlyPlanQuery(new DateOnly(year, month, 15)), CancellationToken.None)).Value;
}
