using Aurora.Coinly.Domain.UnitTests.Categories;
using static Aurora.Coinly.Domain.UnitTests.Budgets.BudgetData;

namespace Aurora.Coinly.Domain.UnitTests.Budgets;

public class BudgetTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Fixed);

        // Act: any day of the month means the month
        var result = CreateBudget(subcategory, 45m, new DateOnly(2026, 3, 20), new DateOnly(2026, 8, 31));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var budget = result.Value;
        budget.UserId.Should().Be(subcategory.Category.UserId);
        budget.SubcategoryId.Should().Be(subcategory.Id);
        budget.Subcategory.Should().BeSameAs(subcategory);
        budget.Currency.Should().Be(Currency.Usd);
        budget.StartMonth.Should().Be(Month(3));
        budget.LastMonth.Should().Be(Month(8));
        budget.CreatedOnUtc.Should().Be(CreatedOnUtc);
        budget.UpdatedOnUtc.Should().BeNull();
        budget.Amounts.Select(x => (x.FromMonth, x.Amount)).Should().Equal((Month(3), new Money(45m, Currency.Usd)));
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsNotFixedOrVariable()
    {
        // Arrange
        var occasional = CategoryData.GetSubcategory(BudgetType.Occasional);
        var income = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();

        // Act & Assert
        AssertFails(CreateBudget(occasional), BudgetErrors.TypeNotAllowed);
        AssertFails(CreateBudget(income), BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryOrCategoryIsArchived()
    {
        // Arrange
        var archived = CategoryData.GetSubcategory(BudgetType.Fixed);
        archived.Category.ArchiveSubcategory(archived.Id, CreatedOnUtc);
        var inArchivedCategory = CategoryData.GetSubcategory(BudgetType.Fixed);
        inArchivedCategory.Category.Archive(CreatedOnUtc);

        // Act & Assert
        AssertFails(CreateBudget(archived), CategoryErrors.SubcategoryIsArchived);
        AssertFails(CreateBudget(inArchivedCategory), CategoryErrors.IsArchived);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Fail_WhenAmountIsNotPositive(decimal amount) =>
        AssertFails(CreateBudget(amount: amount), RecurringAmountErrors.InvalidAmount);

    [Fact]
    public void Create_Should_Fail_WhenStartMonthHasPassed() =>
        AssertFails(CreateBudget(startMonth: Month(2)), RecurringAmountErrors.MonthInPast);

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Create_Should_AcceptThePreviousMonth_OnlyOnTheFirstDayInUtc(int day, bool isAccepted)
    {
        // Act: on April 1 in UTC it is still March 31 in Ecuador
        var result = CreateBudget(startMonth: Month(3), today: new DateOnly(2026, 4, day));

        // Assert
        result.IsSuccessful.Should().Be(isAccepted);
    }

    [Fact]
    public void Create_Should_Fail_WhenLastMonthIsBeforeStartMonth()
    {
        AssertFails(CreateBudget(startMonth: Month(5), lastMonth: Month(4)), RecurringAmountErrors.LastMonthBeforeStart);
        CreateBudget(startMonth: Month(5), lastMonth: Month(5)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void GetAmount_Should_RepeatEveryMonthFromTheFirst()
    {
        // Arrange
        var budget = GetBudget();

        // Act & Assert
        budget.GetAmount(Month(2)).Should().BeNull();
        budget.GetAmount(new DateOnly(2026, 3, 31)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(12)).Should().Be(new Money(Amount, Currency.Usd));
        budget.GetAmount(Month(7, 2027)).Should().Be(new Money(Amount, Currency.Usd));
    }

    [Fact]
    public void GetAmount_Should_ReturnNothing_AfterTheLastMonth()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(5));

        // Act & Assert
        budget.GetAmount(Month(5)).Should().NotBeNull();
        budget.GetAmount(Month(6)).Should().BeNull();
    }

    [Theory]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    [InlineData(4, 4, true)]
    [InlineData(5, null, true)]
    [InlineData(6, null, false)]
    [InlineData(1, null, true)]
    public void Overlaps_Should_CompareMonths(int startMonth, int? lastMonth, bool expected)
    {
        // Arrange: from March to May
        var budget = GetBudget(lastMonth: Month(5));

        // Act
        var overlaps = budget.Overlaps(Month(startMonth), lastMonth is null ? null : Month(lastMonth.Value));

        // Assert
        overlaps.Should().Be(expected);
    }

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
