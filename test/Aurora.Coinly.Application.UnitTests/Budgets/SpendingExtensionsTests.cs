using Aurora.Coinly.Application.Budgets;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

public sealed class SpendingExtensionsTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();

    [Fact]
    public async Task Should_AddUpPurchasesByDate_When_TheyArePaidOrPending()
    {
        // Arrange: bought in March; one of them is paid in April
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Transaction paidLater = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 31), 80m);
        paidLater.Pay(TransactionCommandData.GetWallet(BudgetCommandData.UserId), new DateOnly(2026, 4, 5), BudgetCommandData.UtcNow);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 1), 100m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 20m),
            paidLater,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 7m, "EUR"));

        // Act
        List<SubcategorySpending> spending = await GetMarchSpending();

        // Assert
        spending.Should().BeEquivalentTo(
        [
            new SubcategorySpending(subcategory.Id, BudgetType.Variable, Currency.Usd, 3, 200m),
            new SubcategorySpending(subcategory.Id, BudgetType.Variable, Currency.Eur, 3, 7m)
        ]);
    }

    [Fact]
    public async Task Should_LeaveOutWhatIsNotAPurchaseOfTheMonth()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Transaction voided = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10));
        voided.Void(BudgetCommandData.Today, BudgetCommandData.UtcNow);
        _dbContext.Seed(
            c => c.Transactions,
            voided,
            TransactionCommandData.GetPlannedTransaction(subcategory, new DateOnly(2026, 3, 20)),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 2, 28)),
            TransactionCommandData.GetPendingExpense(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId), new DateOnly(2026, 3, 10)),
            TransactionCommandData.GetPaidTransaction(
                TransactionCommandData.GetSubcategory(BudgetCommandData.UserId, TransactionType.Income),
                new DateOnly(2026, 3, 10)));

        // Act
        List<SubcategorySpending> spending = await GetMarchSpending();

        // Assert
        spending.Should().BeEmpty();
    }

    private Task<List<SubcategorySpending>> GetMarchSpending() => _dbContext.GetSpendingAsync(
        BudgetCommandData.UserId,
        DateRange.OfMonth(BudgetCommandData.Today),
        CancellationToken.None);
}
