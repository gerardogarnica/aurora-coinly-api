using Aurora.Coinly.Application.Dashboard;
using Aurora.Coinly.Application.Dashboard.GetSummary;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Application.UnitTests.Wallets;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.GetSummary;

public sealed class GetDashboardSummaryHandlerTests
{
    private readonly ICoinlyDbContextFactory _dbContextFactory = Substitute.For<ICoinlyDbContextFactory>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly List<Transaction> _transactions = [];
    private readonly List<Subcategory> _subcategories = [];
    private readonly List<Wallet> _wallets = [];
    private readonly GetDashboardSummaryHandler _handler;

    public GetDashboardSummaryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.Today.Returns(CategoryCommandData.Today);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dbContextFactory
            .CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(CreateDbContext()));
        _handler = new GetDashboardSummaryHandler(_dbContextFactory, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_GroupExpensesByCategoryAndSubcategory_When_MonthHasExpenses()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category food = AddCategory("Alimentación", TransactionType.Expense, "Supermercado");
        AddTransaction(Subcategory(transport, "Combustible"), 30m);
        AddTransaction(Subcategory(transport, "Peajes"), 10m);
        AddTransaction(Subcategory(food, "Supermercado"), 50m);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        List<CategoryExpense> expenses = result.Value.ExpensesByCategory;
        expenses.Select(x => x.Name).Should().Equal("Alimentación", "Transporte");

        CategoryExpense transportExpense = expenses[1];
        transportExpense.CategoryId.Should().Be(transport.Id);
        transportExpense.Icon.Should().Be(CategoryCommandData.IconValue);
        transportExpense.Color.Should().Be(CategoryCommandData.ColorValue);
        transportExpense.Amount.Should().Be(40m);
        transportExpense.Subcategories.Select(x => (x.Name, x.Amount)).Should().Equal(("Combustible", 30m), ("Peajes", 10m));
    }

    [Fact]
    public async Task Should_GroupRemainderInOthers_When_MonthHasMoreThanTenCategories()
    {
        // Arrange
        for (int i = 1; i <= 11; i++)
        {
            Category category = AddCategory($"Categoría {i:00}", TransactionType.Expense, "General");
            AddTransaction(category.Subcategories.First(), i);
        }

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        List<CategoryExpense> expenses = result.Value.ExpensesByCategory;
        expenses.Should().HaveCount(10);
        CategoryExpense others = expenses[^1];
        others.CategoryId.Should().BeNull();
        others.Name.Should().Be("Others");
        others.Amount.Should().Be(3m);
        others.Subcategories.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_CountExpensesUnderNewCategory_When_SubcategoryWasMoved()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Peajes");
        Category vehicle = AddCategory("Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = Subcategory(transport, "Peajes");
        AddTransaction(tolls, 10m);
        transport.MoveSubcategory(tolls.Id, vehicle, CategoryCommandData.UtcNow);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategoryExpense expense = result.Value.ExpensesByCategory.Should().ContainSingle().Subject;
        expense.CategoryId.Should().Be(vehicle.Id);
        expense.Subcategories.Should().ContainSingle(x => x.Name == "Peajes" && x.Amount == 10m);
    }

    [Fact]
    public async Task Should_CountExpenses_When_SubcategoryIsArchived()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Peajes");
        Subcategory tolls = Subcategory(transport, "Peajes");
        AddTransaction(tolls, 10m);
        transport.ArchiveSubcategory(tolls.Id, CategoryCommandData.UtcNow);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.ExpensesByCategory.Should().ContainSingle().Which.Amount.Should().Be(10m);
    }

    [Fact]
    public async Task Should_OnlyCountPendingAndPaidExpenses_When_MonthHasOthers()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Combustible");
        Category salary = AddCategory("Salario", TransactionType.Income, "Sueldo");
        AddTransaction(Subcategory(transport, "Combustible"), 10m);
        AddTransaction(Subcategory(transport, "Combustible"), 20m)
            .Void(CategoryCommandData.Today, CategoryCommandData.UtcNow);
        AddPlannedExpense(Subcategory(transport, "Combustible"), 40m);
        AddTransaction(Subcategory(salary, "Sueldo"), 100m);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategoryExpense expense = result.Value.ExpensesByCategory.Should().ContainSingle().Subject;
        expense.Name.Should().Be("Transporte");
        expense.Amount.Should().Be(10m);
    }

    [Fact]
    public async Task Should_ShowOnlyPendingAndPaid_When_ListingRecentTransactions()
    {
        // Arrange
        Subcategory fuel = Subcategory(AddCategory("Transporte", TransactionType.Expense, "Combustible"), "Combustible");
        Subcategory salary = Subcategory(AddCategory("Salario", TransactionType.Income, "Sueldo"), "Sueldo");
        Transaction pending = AddTransaction(fuel, 10m);
        Transaction paid = AddTransaction(salary, 100m);
        AddTransaction(fuel, 20m).Void(CategoryCommandData.Today, CategoryCommandData.UtcNow);
        AddPlannedExpense(fuel, 40m);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.Value.RecentTransactions.Select(x => x.TransactionId).Should().BeEquivalentTo([pending.Id, paid.Id]);
        result.Value.UpcomingPayments.Select(x => x.TransactionId).Should().Equal(pending.Id);
    }

    [Fact]
    public async Task Should_ShowSingleBalancePerWallet_When_ThereAreArchivedWallets()
    {
        // Arrange
        Wallet archived = WalletCommandData.GetSavingsWallet(CategoryCommandData.UserId, 0m, "Viaje");
        archived.Archive(CategoryCommandData.UtcNow);
        _wallets.Add(archived);
        _wallets.Add(WalletCommandData.GetDailyWallet(CategoryCommandData.UserId, 500m));
        _wallets.Add(WalletCommandData.GetSavingsWallet(CategoryCommandData.UserId, 200m));

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.TotalBalance.Should().Be(700m);
        result.Value.Wallets.Select(x => (x.Name, x.Balance, x.Type, x.Icon)).Should().Equal(
            ("Banco", 500m, WalletType.Daily, WalletCommandData.IconValue),
            ("Emergencia", 200m, WalletType.Savings, WalletCommandData.IconValue));
    }

    private ICoinlyDbContext CreateDbContext()
    {
        ICoinlyDbContext dbContext = Substitute.For<ICoinlyDbContext>();
        dbContext.Seed(c => c.Transactions, _transactions);
        dbContext.Seed(c => c.Subcategories, _subcategories);
        dbContext.Seed(c => c.MonthlySummaries);
        dbContext.Seed(c => c.Wallets, _wallets);

        return dbContext;
    }

    private Category AddCategory(string name, TransactionType type, params string[] subcategoryNames)
    {
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, name, type, subcategoryNames);
        _subcategories.AddRange(category.Subcategories);

        return category;
    }

    private static Subcategory Subcategory(Category category, string name) =>
        category.Subcategories.Single(x => x.Name == name);

    private Transaction AddTransaction(Subcategory subcategory, decimal amount)
    {
        Transaction transaction = subcategory.Type is TransactionType.Income
            ? TransactionCommandData.GetPaidTransaction(subcategory, CategoryCommandData.Today, amount)
            : TransactionCommandData.GetPendingExpense(subcategory, CategoryCommandData.Today, amount);

        _transactions.Add(transaction);

        return transaction;
    }

    private void AddPlannedExpense(Subcategory subcategory, decimal amount) => _transactions.Add(Transaction.Plan(
        CategoryCommandData.UserId,
        TransactionType.Expense,
        "Planned",
        subcategory,
        CategoryCommandData.Today,
        new Money(amount, Currency.Usd),
        null,
        null,
        null,
        CategoryCommandData.UtcNow).Value);
}
