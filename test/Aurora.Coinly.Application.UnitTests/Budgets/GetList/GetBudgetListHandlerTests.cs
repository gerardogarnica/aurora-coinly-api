using Aurora.Coinly.Application.Budgets.GetList;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetList;

public sealed class GetBudgetListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetListHandler _handler;

    public GetBudgetListHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
        _dbContext.Seed(c => c.Subcategories);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetBudgetListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnSpentAndRemaining_When_PurchasesArePaidOrPending()
    {
        // Arrange: 120 paid and 80 still pending
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 2), 120m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 80m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Month.Should().Be(BudgetCommandData.Month(3));
        response.Unbudgeted.Should().BeEmpty();
        CategoryBudgetsResponse category = response.Categories.Should().ContainSingle().Which;
        category.Name.Should().Be("Víveres");
        category.Budgets.Should().Equal(new BudgetSummaryResponse(
            budget.Id,
            subcategory.Id,
            "Supermercado",
            BudgetType.Variable,
            "USD",
            400m,
            200m,
            200m,
            BudgetCommandData.Month(3),
            null));
    }

    [Fact]
    public async Task Should_ReturnNegativeRemaining_When_MoreThanTheBudgetWasSpent()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(subcategory));
        _dbContext.Seed(c => c.Transactions, TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 430m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Single().Budgets.Single().Remaining.Should().Be(-30m);
    }

    [Fact]
    public async Task Should_AddUpEachCategoryByCurrency()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Víveres", TransactionType.Expense, "Tiendas", "Panadería", "Supermercado");
        Subcategory[] subcategories = [.. category.Subcategories];
        _dbContext.Seed(
            c => c.Budgets,
            BudgetCommandData.GetBudget(subcategories[0], 45m),
            BudgetCommandData.GetBudget(subcategories[1], 30m, currencyCode: "EUR"),
            BudgetCommandData.GetBudget(subcategories[2], 400m));
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategories[0], new DateOnly(2026, 3, 2), 50m),
            TransactionCommandData.GetPendingExpense(subcategories[2], new DateOnly(2026, 3, 2), 100m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        CategoryBudgetsResponse result = response.Categories.Should().ContainSingle().Which;
        result.Budgets.Select(x => x.SubcategoryName).Should().Equal("Panadería", "Supermercado", "Tiendas");
        result.Totals.Should().Equal(
            new BudgetTotalResponse("EUR", 30m, 0m, 30m),
            new BudgetTotalResponse("USD", 445m, 150m, 295m));
    }

    [Theory]
    [InlineData(2, 2026, null)]
    [InlineData(4, 2026, 400)]
    [InlineData(5, 2026, 450)]
    [InlineData(1, 2027, 450)]
    [InlineData(2, 2027, null)]
    public async Task Should_ShowTheAmountOfThatMonth_When_ItIsInForce(int month, int year, int? expected)
    {
        // Arrange: 400 from March 2026, 450 from May, and it ends in January 2027
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId),
            lastMonth: BudgetCommandData.Month(1, 2027));
        budget.ChangeAmount(450m, BudgetCommandData.Month(5), BudgetCommandData.Today, BudgetCommandData.UtcNow);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        MonthlyBudgetsResponse response = await GetMonth(month, year);

        // Assert
        response.Categories.SelectMany(x => x.Budgets).Select(x => (int?)x.Amount).SingleOrDefault().Should().Be(expected);
    }

    [Fact]
    public async Task Should_ReturnUnbudgetedSpending_When_ThereIsNoBudgetInThatCurrency()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
        Subcategory budgeted = category.Subcategories.First();
        Subcategory unbudgeted = category.Subcategories.Last();
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(budgeted));
        _dbContext.Seed(c => c.Subcategories, category.Subcategories);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(budgeted, new DateOnly(2026, 3, 2), 7m, "EUR"),
            TransactionCommandData.GetPendingExpense(unbudgeted, new DateOnly(2026, 3, 2), 15m));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Single().Budgets.Single().Spent.Should().Be(0m);
        response.Unbudgeted.Should().Equal(
            new UnbudgetedSpendingResponse(category.Id, "Víveres", budgeted.Id, "Supermercado", "EUR", 7m),
            new UnbudgetedSpendingResponse(category.Id, "Víveres", unbudgeted.Id, "Tiendas", "USD", 15m));
    }

    [Fact]
    public async Task Should_LeaveOutOccasionalSpending_When_SubcategoryHasAGoalThatMonth()
    {
        // Arrange: the goal was in force until March, and now the subcategory is variable
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(BudgetCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        goal.End(BudgetCommandData.Today, BudgetCommandData.UtcNow);
        subcategory.Category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Variable, BudgetCommandData.UtcNow);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(c => c.Subcategories, subcategory);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 900m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 2), 50m));

        // Act & Assert
        (await GetMonth(3)).Unbudgeted.Should().BeEmpty();
        (await GetMonth(4)).Unbudgeted.Single().Amount.Should().Be(50m);
    }

    [Fact]
    public async Task Should_FollowTheSubcategory_When_ItMovesToOtherCategory()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, name: "Peajes", categoryName: "Transporte");
        Category target = CategoryCommandData.GetCategory(BudgetCommandData.UserId, "Vehículo");
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(subcategory));
        _dbContext.Seed(c => c.Transactions, TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 2), 12m));
        subcategory.Category.MoveSubcategory(subcategory.Id, target, BudgetCommandData.UtcNow);

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        CategoryBudgetsResponse category = response.Categories.Should().ContainSingle().Which;
        category.Name.Should().Be("Vehículo");
        category.Budgets.Single().Spent.Should().Be(12m);
    }

    [Fact]
    public async Task Should_ExcludeBudgetsOfOtherUsers()
    {
        // Arrange
        _dbContext.Seed(c => c.Budgets, BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId)));

        // Act
        MonthlyBudgetsResponse response = await GetMonth(3);

        // Assert
        response.Categories.Should().BeEmpty();
    }

    private async Task<MonthlyBudgetsResponse> GetMonth(int month, int year = 2026) =>
        (await _handler.Handle(new GetBudgetListQuery(new DateOnly(year, month, 15)), CancellationToken.None)).Value;
}
