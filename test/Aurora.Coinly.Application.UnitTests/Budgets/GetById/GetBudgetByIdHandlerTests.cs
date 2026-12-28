using System.Runtime.CompilerServices;
using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.Budgets.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;
using Aurora.Coinly.Domain.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets.GetById;

public sealed class GetBudgetByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetBudgetByIdHandler _handler;

    public GetBudgetByIdHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _handler = new GetBudgetByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ShowTheCurrentDescription_When_TransactionWasEdited()
    {
        // Arrange
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 10));
        Budget budget = GetBudget(subcategory.Category);
        budget.AssignTransaction(transaction);
        transaction.Update(
            "Gasolina",
            subcategory,
            transaction.TransactionDate,
            transaction.Amount,
            transaction.PaymentMethod,
            transaction.Wallet,
            null,
            TransactionCommandData.Today,
            TransactionCommandData.UtcNow);
        _dbContext.Seed(c => c.Budgets, budget);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<BudgetModel> result = await _handler.Handle(new GetBudgetByIdQuery(budget.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        BudgetPeriodModel march = result.Value.Periods.Single(x => x.Transactions.Count > 0);
        march.SpentAmount.Should().Be(10m);
        march.Transactions.Should().Equal(
            new BudgetTransactionModel(transaction.Id, "Gasolina", new DateOnly(2026, 3, 10), 10m));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Budget budget = GetBudget(TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId).Category);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result<BudgetModel> result = await _handler.Handle(new GetBudgetByIdQuery(budget.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
    }

    // The factory only keeps the id of the category: EF Core loads the navigation
    private static Budget GetBudget(Category category)
    {
        var budget = Budget.Create(
            category.UserId,
            category,
            2026,
            BudgetFrequency.Monthly,
            new Money(100m, Currency.Usd),
            TransactionCommandData.UtcNow,
            new BudgetPeriodService());
        SetCategory(budget, category);

        return budget;
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Category")]
    private static extern void SetCategory(Budget budget, Category category);
}
