using Aurora.Coinly.Application.Budgets.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetByIdHandler _handler;

    public GetBudgetByIdHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetBudgetByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnThePurchasesThatAddUpToWhatWasSpent()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        budget.ChangeAmount(450m, BudgetCommandData.Month(5), BudgetCommandData.Today, BudgetCommandData.UtcNow);
        Transaction pending = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 80m);
        Transaction paid = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 2), 120m);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(
            c => c.Transactions,
            pending,
            paid,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 1), 9m),
            TransactionCommandData.GetPendingExpense(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), new DateOnly(2026, 3, 10), 9m));

        // Act
        Result<BudgetResponse> result = await GetBudget(budget, 3);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        BudgetResponse response = result.Value;
        response.Category.CategoryName.Should().Be("Víveres");
        response.Category.SubcategoryName.Should().Be("Supermercado");
        response.BudgetType.Should().Be(BudgetType.Variable);
        (response.Amount, response.Spent, response.Remaining).Should().Be((400m, 200m, 200m));
        response.Amounts.Should().Equal(
            new BudgetAmountResponse(BudgetCommandData.Month(3), 400m),
            new BudgetAmountResponse(BudgetCommandData.Month(5), 450m));
        response.Purchases.Should().Equal(
            new BudgetPurchaseResponse(paid.Id, new DateOnly(2026, 3, 2), paid.Description, 120m, TransactionStatus.Paid),
            new BudgetPurchaseResponse(pending.Id, new DateOnly(2026, 3, 10), pending.Description, 80m, TransactionStatus.Pending));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItIsNotInForceThatMonth()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId),
            lastMonth: BudgetCommandData.Month(5));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act & Assert
        (await GetBudget(budget, 2)).Error.Should().Be(BudgetErrors.NotFound);
        (await GetBudget(budget, 6)).Error.Should().Be(BudgetErrors.NotFound);
        (await GetBudget(budget, 5)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result<BudgetResponse> result = await GetBudget(budget, 3);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
    }

    private Task<Result<BudgetResponse>> GetBudget(Budget budget, int month) =>
        _handler.Handle(new GetBudgetByIdQuery(budget.Id, new DateOnly(2026, month, 15)), CancellationToken.None);
}
