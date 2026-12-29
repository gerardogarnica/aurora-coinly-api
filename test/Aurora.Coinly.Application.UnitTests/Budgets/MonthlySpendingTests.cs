using Aurora.Coinly.Application.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Budgets;

public sealed class MonthlySpendingTests
{
    [Fact]
    public void Should_CountInTheBudget_When_CurrencyIsTheSame()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd);

        // Act
        var result = MonthlySpending.Allocate([budget], [], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(spent.Amount);
        result.Unbudgeted.Should().BeEmpty();
        result.Occasional.Should().BeEmpty();
    }

    [Fact]
    public void Should_CountAsUnbudgeted_When_TheBudgetHasOtherCurrency()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Eur);

        // Act
        var result = MonthlySpending.Allocate([budget], [], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(0m);
        result.Unbudgeted.Should().Equal(spent);
    }

    [Fact]
    public void Should_StayInTheBudget_When_SubcategoryBecameOccasionalLater()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        SubcategorySpending spent = GetSpending(budget.Subcategory, Currency.Usd) with { BudgetType = BudgetType.Occasional };

        // Act
        var result = MonthlySpending.Allocate([budget], [], [spent]);

        // Assert
        result.GetSpent(budget).Should().Be(spent.Amount);
        result.Occasional.Should().BeEmpty();
    }

    [Fact]
    public void Should_StayAsOccasional_When_SubcategoryHadAGoalThatMonth()
    {
        // Arrange: it is variable now
        SubcategorySpending spent = GetSpending(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), Currency.Usd);

        // Act
        var result = MonthlySpending.Allocate([], [spent.SubcategoryId], [spent]);

        // Assert
        result.Occasional.Should().Equal(spent);
        result.Unbudgeted.Should().BeEmpty();
    }

    [Fact]
    public void Should_DependOnTheCurrentType_When_ThereIsNoBudget()
    {
        // Arrange
        SubcategorySpending variable = GetSpending(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId), Currency.Usd);
        SubcategorySpending occasional = GetSpending(
            BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, BudgetType.Occasional),
            Currency.Usd);

        // Act
        var result = MonthlySpending.Allocate([], [], [variable, occasional]);

        // Assert
        result.Unbudgeted.Should().Equal(variable);
        result.Occasional.Should().Equal(occasional);
    }

    [Fact]
    public void Should_CountOnce_When_TwoSimultaneousCreationsLeftADuplicate()
    {
        // Arrange
        Budget budget = GetBudget(BudgetType.Variable);
        Budget duplicate = BudgetCommandData.GetBudget(budget.Subcategory);

        // Act
        var result = MonthlySpending.Allocate([budget, duplicate], [], [GetSpending(budget.Subcategory, Currency.Usd)]);

        // Assert
        (result.GetSpent(budget) + result.GetSpent(duplicate)).Should().Be(25m);
        result.Unbudgeted.Should().BeEmpty();
    }

    private static Budget GetBudget(BudgetType budgetType) =>
        BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, budgetType));

    private static SubcategorySpending GetSpending(Subcategory subcategory, Currency currency) =>
        new(subcategory.Id, subcategory.BudgetType, currency, 3, 25m);
}
