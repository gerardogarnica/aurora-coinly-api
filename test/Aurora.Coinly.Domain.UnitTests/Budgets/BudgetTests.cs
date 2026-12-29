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

    [Theory]
    [InlineData(BudgetType.Fixed, BudgetType.Fixed)]
    [InlineData(BudgetType.Variable, BudgetType.Variable)]
    [InlineData(BudgetType.Occasional, BudgetType.Variable)]
    public void Type_Should_FollowItsSubcategory(BudgetType currentType, BudgetType expected)
    {
        // Arrange
        var budget = GetBudget();

        // Act
        budget.Subcategory.Category.UpdateSubcategory(
            budget.SubcategoryId,
            budget.Subcategory.Name,
            currentType,
            UpdatedOnUtc);

        // Assert
        budget.Type.Should().Be(expected);
    }

    [Fact]
    public void ChangeAmount_Should_KeepThePreviousMonths()
    {
        // Arrange
        var budget = GetBudget();

        // Act
        var result = budget.ChangeAmount(450m, new DateOnly(2026, 5, 20), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 3, 4, 5, 6).Should().Equal(400m, 400m, 450m, 450m);
        budget.GetAmount(Month(1, 2027)).Should().Be(new Money(450m, Currency.Usd));
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void ChangeAmount_Should_KeepLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);

        // Act
        var result = budget.ChangeAmount(420m, Month(4), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 3, 4, 5, 6).Should().Equal(400m, 420m, 450m, 450m);
    }

    [Fact]
    public void ChangeAmount_Should_ReplaceTheAmount_WhenThatMonthAlreadyChanged()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);

        // Act
        budget.ChangeAmount(500m, Month(5), Today, UpdatedOnUtc);
        budget.ChangeAmount(410m, Month(3), Today, UpdatedOnUtc);

        // Assert
        GetAmounts(budget, 3, 4, 5).Should().Equal(410m, 410m, 500m);
        budget.Amounts.Should().HaveCount(2);
    }

    [Fact]
    public void ChangeAmount_Should_ChangeNothing_WhenItIsRefused()
    {
        // Arrange: from April to June
        var budget = GetBudget(startMonth: Month(4), lastMonth: Month(6));

        // Act & Assert
        AssertFails(budget.ChangeAmount(0m, Month(5), Today, UpdatedOnUtc), RecurringAmountErrors.InvalidAmount);
        AssertFails(budget.ChangeAmount(450m, Month(2), Today, UpdatedOnUtc), RecurringAmountErrors.MonthInPast);
        AssertFails(budget.ChangeAmount(450m, Month(3), Today, UpdatedOnUtc), RecurringAmountErrors.MonthOutOfRange);
        AssertFails(budget.ChangeAmount(450m, Month(7), Today, UpdatedOnUtc), RecurringAmountErrors.MonthOutOfRange);
        AssertFails(budget.ChangeAmount(450m, Month(8), new DateOnly(2026, 8, 15), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        budget.Amounts.Should().ContainSingle().Which.Amount.Amount.Should().Be(Amount);
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void Changes_Should_Fail_WhenSubcategoryNoLongerAdmitsThem()
    {
        // Arrange
        var archived = GetBudget();
        archived.Subcategory.Category.ArchiveSubcategory(archived.SubcategoryId, UpdatedOnUtc);
        var occasional = GetBudget();
        occasional.Subcategory.Category.UpdateSubcategory(
            occasional.SubcategoryId,
            occasional.Subcategory.Name,
            BudgetType.Occasional,
            UpdatedOnUtc);

        // Act & Assert
        AssertFails(archived.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc), CategoryErrors.SubcategoryIsArchived);
        AssertFails(archived.SetLastMonth(Month(5), Today, UpdatedOnUtc), CategoryErrors.SubcategoryIsArchived);
        AssertFails(occasional.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc), BudgetErrors.TypeNotAllowed);
        AssertFails(occasional.SetLastMonth(null, Today, UpdatedOnUtc), BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public void SetLastMonth_Should_EndItAndDropLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(5), Today, UpdatedOnUtc);
        budget.ChangeAmount(500m, Month(8), Today, UpdatedOnUtc);

        // Act
        var result = budget.SetLastMonth(new DateOnly(2026, 6, 30), Today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(6));
        GetAmounts(budget, 3, 5, 6, 7).Should().Equal(400m, 450m, 450m, null);
        budget.Amounts.Should().HaveCount(2);
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void SetLastMonth_Should_MoveItOrTakeItOff()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(6));

        // Act & Assert
        budget.SetLastMonth(Month(9), Today, UpdatedOnUtc).IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(9));
        budget.SetLastMonth(null, Today, UpdatedOnUtc).IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().BeNull();
        budget.GetAmount(Month(3, 2028)).Should().NotBeNull();
    }

    [Fact]
    public void SetLastMonth_Should_AcceptThePreviousMonth_AndCannotBeUndone()
    {
        // Arrange
        var budget = GetBudget();
        var today = new DateOnly(2026, 5, 10);

        // Act
        var result = budget.SetLastMonth(Month(4), today, UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        GetAmounts(budget, 4, 5).Should().Equal(400m, null);
        AssertFails(budget.SetLastMonth(null, today, UpdatedOnUtc), RecurringAmountErrors.HasEnded);
    }

    [Fact]
    public void SetLastMonth_Should_ChangeNothing_WhenItIsRefused()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(6));

        // Act & Assert
        AssertFails(budget.SetLastMonth(Month(2), Today, UpdatedOnUtc), RecurringAmountErrors.LastMonthBeforeStart);
        AssertFails(budget.SetLastMonth(Month(3), new DateOnly(2026, 5, 10), UpdatedOnUtc), RecurringAmountErrors.MonthInPast);
        AssertFails(budget.SetLastMonth(null, new DateOnly(2026, 7, 10), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        budget.LastMonth.Should().Be(Month(6));
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void EndBy_Should_EndItAndDropLaterChanges()
    {
        // Arrange
        var budget = GetBudget();
        budget.ChangeAmount(450m, Month(8), Today, CreatedOnUtc);

        // Act
        var hasMonths = budget.EndBy(new DateOnly(2026, 5, 10), UpdatedOnUtc);

        // Assert
        hasMonths.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(5));
        budget.Amounts.Should().ContainSingle();
        budget.UpdatedOnUtc.Should().Be(UpdatedOnUtc);
    }

    [Fact]
    public void EndBy_Should_ChangeNothing_WhenItEndsBefore()
    {
        // Arrange
        var budget = GetBudget(lastMonth: Month(4));

        // Act
        var hasMonths = budget.EndBy(Month(5), UpdatedOnUtc);

        // Assert
        hasMonths.Should().BeTrue();
        budget.LastMonth.Should().Be(Month(4));
        budget.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void EndBy_Should_ReturnFalse_WhenNoMonthIsLeft()
    {
        // Arrange
        var budget = GetBudget(startMonth: Month(6));

        // Act & Assert
        budget.EndBy(Month(5), UpdatedOnUtc).Should().BeFalse();
        budget.EndBy(Month(6), UpdatedOnUtc).Should().BeTrue();
    }

    [Fact]
    public void Discard_Should_Fail_WhenItAlreadyCountedInAPastMonth()
    {
        // Arrange
        var budget = GetBudget();

        // Act & Assert
        budget.Discard(Today).IsSuccessful.Should().BeTrue();
        budget.Discard(new DateOnly(2026, 4, 1)).IsSuccessful.Should().BeTrue();
        AssertFails(budget.Discard(new DateOnly(2026, 4, 2)), RecurringAmountErrors.AlreadyStarted);
        GetBudget(startMonth: Month(9)).Discard(Today).IsSuccessful.Should().BeTrue();
    }

    private static IEnumerable<decimal?> GetAmounts(Budget budget, params int[] months) =>
        months.Select(x => budget.GetAmount(Month(x))?.Amount);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
