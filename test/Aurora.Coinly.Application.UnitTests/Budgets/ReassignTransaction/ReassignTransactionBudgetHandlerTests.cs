using Aurora.Coinly.Application.Budgets.ReassignTransaction;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ReassignTransaction;

public sealed class ReassignTransactionBudgetHandlerTests
{
    private static readonly DateOnly PaymentDate = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly ReassignTransactionBudgetHandler _handler;

    public ReassignTransactionBudgetHandlerTests() => _handler = new ReassignTransactionBudgetHandler(_dbContext);

    [Fact]
    public async Task Should_AddItToTheBudgetOfItsCategory_When_TransactionIsPaid()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Budget otherBudget = GetBudget(GetCategory("Vehículo"));
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget, otherBudget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(1);
        CountIn(otherBudget, transaction).Should().Be(0);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CountItOnce_When_TheEventIsRepeated()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget);
        await Reassign(transaction);
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(1);
    }

    [Fact]
    public async Task Should_MoveItToTheOtherBudget_When_SubcategoryWasMovedToOtherCategory()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Category vehicle = GetCategory("Vehículo", "Mantenimiento");
        Subcategory tolls = transport.Subcategories.First();
        Budget transportBudget = GetBudget(transport);
        Budget vehicleBudget = GetBudget(vehicle);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(tolls, PaymentDate);
        transportBudget.AssignTransaction(transaction);
        transport.MoveSubcategory(tolls.Id, vehicle, TransactionCommandData.UtcNow);
        Seed(transaction, transportBudget, vehicleBudget);

        // Act
        await Reassign(transaction);

        // Assert
        CountIn(transportBudget, transaction).Should().Be(0);
        CountIn(vehicleBudget, transaction).Should().Be(1);
    }

    [Fact]
    public async Task Should_TakeItOutOfItsBudget_When_TransactionIsNoLongerPaid()
    {
        // Arrange: the budget counted a payment that was undone later
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        budget.AssignTransaction(transaction);
        transaction.UndoPayment(TransactionCommandData.Today, TransactionCommandData.UtcNow);
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_NotCountIt_When_CurrencyIsNotTheOneOfTheBudget()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            transport.Subcategories.First(),
            PaymentDate,
            currencyCode: "EUR");
        Seed(transaction, budget);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_Succeed_When_ThereIsNoBudget()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            GetCategory("Transporte").Subcategories.First(),
            PaymentDate);
        Seed(transaction);

        // Act
        Result result = await Reassign(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_NotUseTheBudgetOfOtherUser_When_ItHasTheSameCategory()
    {
        // Arrange
        Category transport = GetCategory("Transporte");
        Budget budget = GetBudget(transport, TransactionCommandData.OtherUserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(transport.Subcategories.First(), PaymentDate);
        Seed(transaction, budget);

        // Act
        await Reassign(transaction);

        // Assert
        CountIn(budget, transaction).Should().Be(0);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TransactionDoesNotExist()
    {
        // Arrange
        _dbContext.Seed(c => c.Transactions);

        // Act
        Result result = await _handler.Handle(new ReassignTransactionBudgetCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }

    private Task<Result> Reassign(Transaction transaction) =>
        _handler.Handle(new ReassignTransactionBudgetCommand(transaction.Id), CancellationToken.None);

    private void Seed(Transaction transaction, params Budget[] budgets)
    {
        _dbContext.Seed(c => c.Transactions, transaction);
        _dbContext.Seed(c => c.Budgets, budgets);
    }

    private static int CountIn(Budget budget, Transaction transaction) =>
        budget.Periods.SelectMany(x => x.Transactions).Count(x => x.TransactionId == transaction.Id);

    private static Category GetCategory(string name, string subcategoryName = "Peajes") =>
        CategoryCommandData.GetCategory(TransactionCommandData.UserId, name, TransactionType.Expense, subcategoryName);

    private static Budget GetBudget(Category category, Guid? userId = null) => Budget.Create(
        userId ?? category.UserId,
        category,
        PaymentDate.Year,
        BudgetFrequency.Monthly,
        new Money(100m, Currency.Usd),
        TransactionCommandData.UtcNow,
        new BudgetPeriodService());
}
