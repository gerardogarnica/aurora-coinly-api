using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Transactions;
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

public class BudgetTests : BaseTest
{
    private static readonly DateOnly PaymentDate = new(2026, 3, 10);

    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var budget = Budget.Create(
            UserData.GetUser().Id,
            category,
            BudgetData.Year,
            BudgetData.Frequency,
            BudgetData.AmountLimit,
            DateTime.UtcNow,
            new BudgetPeriodService());

        // Assert
        budget.CategoryId.Should().Be(category.Id);
        budget.Year.Should().Be(BudgetData.Year);
        budget.Frequency.Should().Be(BudgetData.Frequency);
    }

    [Fact]
    public void Create_Should_GeneratePeriods()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var budget = Budget.Create(
            UserData.GetUser().Id,
            category,
            BudgetData.Year,
            BudgetData.Frequency,
            BudgetData.AmountLimit,
            DateTime.UtcNow,
            new BudgetPeriodService());

        // Assert
        budget.Periods.Should().NotBeEmpty();
        budget.Periods.Should().HaveCount(12);
        budget.Periods.Should().AllSatisfy(p =>
        {
            p.Period.Should().BeOfType<DateRange>();
            p.Limit.Should().Be(BudgetData.AmountLimit);
        });
    }

    [Fact]
    public void UpdateLimit_Should_SetProperties()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var updatedAmountLimit = new Money(200.0m, Currency.Usd);
        var period = budget.Periods.First();

        // Act
        var result = budget.UpdateLimit(
            period.Id,
            updatedAmountLimit,
            DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        period.Should().NotBeNull();
        period.Limit.Should().Be(updatedAmountLimit);
        period.UpdatedOnUtc.Should().NotBeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenPeriodIdIsInvalid()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var updatedAmountLimit = new Money(100.0m, Currency.Usd);

        // Act
        var result = budget.UpdateLimit(
            Guid.NewGuid(),
            updatedAmountLimit,
            DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.PeriodNotFound);
    }

    [Fact]
    public void AssignTransaction_Should_AddItToThePeriodOfItsPaymentDate()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var transaction = TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate);

        // Act
        var isAssigned = budget.AssignTransaction(transaction);

        // Assert
        isAssigned.Should().BeTrue();
        var period = budget.Periods.Single(x => x.Transactions.Count > 0);
        period.Period.Contains(PaymentDate).Should().BeTrue();
        var budgetTransaction = period.Transactions.Single();
        budgetTransaction.TransactionId.Should().Be(transaction.Id);
        budgetTransaction.TransactionDate.Should().Be(PaymentDate);
        budgetTransaction.Amount.Should().Be(TransactionData.Amount);
    }

    [Fact]
    public void AssignTransaction_Should_AddIt_WhenItIsInAnySubcategoryOfTheCategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var subcategory = category.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);

        // Act
        var isAssigned = budget.AssignTransaction(TransactionData.GetPaidExpense(subcategory, PaymentDate));

        // Assert
        isAssigned.Should().BeTrue();
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItIsInOtherCategory()
    {
        // Arrange
        var budget = BudgetData.GetBudget(CategoryData.GetCategory());
        var other = CategoryData.GetCategory();

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(other.Subcategories.First(), PaymentDate));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItIsNotPaid()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetTransaction(category, PaymentMethodData.GetPaymentMethod()));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenItWasPaidInOtherYear()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate.AddYears(1)));
    }

    [Fact]
    public void AssignTransaction_Should_IgnoreIt_WhenCurrencyIsNotTheOneOfTheLimit()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);

        // Act & Assert
        AssertIsIgnored(budget, TransactionData.GetPaidExpense(
            category.Subcategories.First(),
            PaymentDate,
            new Money(10m, Currency.Eur)));
    }

    [Fact]
    public void RemoveTransaction_Should_TakeItOutOfAnyPeriod()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var january = TransactionData.GetPaidExpense(category.Subcategories.First(), new DateOnly(2026, 1, 31));
        var december = TransactionData.GetPaidExpense(category.Subcategories.First(), new DateOnly(2026, 12, 1));
        budget.AssignTransaction(january);
        budget.AssignTransaction(december);

        // Act
        var isRemoved = budget.RemoveTransaction(january.Id);

        // Assert
        isRemoved.Should().BeTrue();
        budget.Periods.SelectMany(x => x.Transactions).Should().ContainSingle(x => x.TransactionId == december.Id);
    }

    [Fact]
    public void RemoveTransaction_Should_ChangeNothing_WhenItIsNotInTheBudget()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate));

        // Act
        var isRemoved = budget.RemoveTransaction(Guid.NewGuid());

        // Assert
        isRemoved.Should().BeFalse();
        budget.Periods.SelectMany(x => x.Transactions).Should().ContainSingle();
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public void GetSpentAmount_Should_AddUpInTheCurrencyOfTheLimit(string currencyCode)
    {
        // Arrange
        var currency = Currency.FromCode(currencyCode);
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category, new Money(15m, currency));
        var amount = new Money(10m, currency);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate, amount));
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.Last(), PaymentDate, amount));

        // Act
        var period = budget.Periods.Single(x => x.Period.Contains(PaymentDate));

        // Assert
        period.GetSpentAmount().Should().Be(new Money(20m, currency));
        period.IsExceeded().Should().BeTrue();
    }

    [Fact]
    public void GetSpentAmount_Should_BeZero_WhenTheLimitChangedToOtherCurrency()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        budget.AssignTransaction(TransactionData.GetPaidExpense(category.Subcategories.First(), PaymentDate));
        var period = budget.Periods.Single(x => x.Period.Contains(PaymentDate));

        // Act
        budget.UpdateLimit(period.Id, new Money(15m, Currency.Eur), TransactionData.UpdatedOnUtc);

        // Assert
        period.GetSpentAmount().Should().Be(Money.Zero(Currency.Eur));
        period.IsExceeded().Should().BeFalse();
    }

    private static void AssertIsIgnored(Budget budget, Transaction transaction)
    {
        budget.AssignTransaction(transaction).Should().BeFalse();
        budget.Periods.Should().OnlyContain(x => x.Transactions.Count == 0);
    }
}
