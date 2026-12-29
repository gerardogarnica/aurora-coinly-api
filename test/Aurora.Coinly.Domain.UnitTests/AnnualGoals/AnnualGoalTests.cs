using Aurora.Coinly.Domain.UnitTests.Categories;
using static Aurora.Coinly.Domain.UnitTests.AnnualGoals.AnnualGoalData;

namespace Aurora.Coinly.Domain.UnitTests.AnnualGoals;

public class AnnualGoalTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Occasional);

        // Act
        var result = CreateGoal(subcategory, 600m, new DateOnly(2026, 7, 10), 120m);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var goal = result.Value;
        goal.UserId.Should().Be(subcategory.Category.UserId);
        goal.SubcategoryId.Should().Be(subcategory.Id);
        goal.StartMonth.Should().Be(Month(7));
        goal.LastMonth.Should().BeNull();
        goal.SpentBefore.Should().Be(new Money(120m, Currency.Usd));
        goal.GetGoal(2026).Should().Be(new Money(600m, Currency.Usd));
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsNotOccasional()
    {
        // Arrange
        var income = CategoryData.GetCategory(TransactionType.Income).Subcategories.First();

        // Act & Assert
        AssertFails(CreateGoal(CategoryData.GetSubcategory(BudgetType.Fixed)), AnnualGoalErrors.TypeNotAllowed);
        AssertFails(CreateGoal(CategoryData.GetSubcategory(BudgetType.Variable)), AnnualGoalErrors.TypeNotAllowed);
        AssertFails(CreateGoal(income), AnnualGoalErrors.TypeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        // Arrange
        var archived = CategoryData.GetSubcategory(BudgetType.Occasional);
        archived.Category.ArchiveSubcategory(archived.Id, CreatedOnUtc);

        // Act & Assert
        AssertFails(CreateGoal(archived), CategoryErrors.SubcategoryIsArchived);
        AssertFails(CreateGoal(amount: 0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(CreateGoal(startMonth: Month(1), today: new DateOnly(2026, 2, 15)), RecurringAmountErrors.MonthInPast);
    }

    [Fact]
    public void GetContribution_Should_SplitTheGoalInTwelveMonths()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act & Assert
        GetYear(goal, 2026).Should().AllBeEquivalentTo(100m).And.HaveCount(12);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(100m).And.HaveCount(12);
        goal.GetContribution(Month(12, 2025)).Should().BeNull();
    }

    [Fact]
    public void GetContribution_Should_SplitWhatIsMissingBetweenTheMonthsLeft()
    {
        // Arrange: 600 from July, with 120 already spent that year
        var goal = GetGoal(600m, Month(7), 120m);

        // Act & Assert
        GetYear(goal, 2026).Should().Equal(80m, 80m, 80m, 80m, 80m, 80m);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(50m).And.HaveCount(12);
    }

    [Fact]
    public void GetContribution_Should_LeaveTheRestToDecember()
    {
        // Arrange
        var goal = GetGoal(100m);

        // Act
        var contributions = GetYear(goal, 2026);

        // Assert
        contributions.Take(11).Should().AllBeEquivalentTo(8.33m);
        contributions[11].Should().Be(8.37m);
        contributions.Sum().Should().Be(100m);
    }

    [Fact]
    public void GetContribution_Should_KeepThePreviousMonths_WhenTheGoalGoesUp()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act
        goal.ChangeAmount(1800m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        GetYear(goal, 2026).Should().Equal(100m, 100m, 100m, 100m, 100m, 100m, 200m, 200m, 200m, 200m, 200m, 200m);
        GetYear(goal, 2027).Should().AllBeEquivalentTo(150m);
    }

    [Fact]
    public void GetContribution_Should_RoundAgain_WhenTheGoalChanges()
    {
        // Arrange: 49.98 were set aside until June, so 150.02 are left
        var goal = GetGoal(100m);

        // Act
        goal.ChangeAmount(200m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        var contributions = GetYear(goal, 2026);
        contributions.Skip(6).Should().Equal(25m, 25m, 25m, 25m, 25m, 25.02m);
        contributions.Sum().Should().Be(200m);
    }

    [Fact]
    public void GetContribution_Should_BeZero_WhenTheGoalIsAlreadyCovered()
    {
        // Arrange
        var spentMore = GetGoal(600m, Month(7), 700m);
        var goesDown = GetGoal(1200m);

        // Act: 600 were set aside until June
        goesDown.ChangeAmount(500m, Month(7), new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        GetYear(spentMore, 2026).Should().AllBeEquivalentTo(0m);
        GetYear(spentMore, 2027).Should().AllBeEquivalentTo(50m);
        GetYear(goesDown, 2026).Skip(6).Should().AllBeEquivalentTo(0m);
    }

    [Fact]
    public void GetContribution_Should_TakeEverything_WhenItStartsInDecember()
    {
        // Arrange
        var goal = GetGoal(100m, Month(12), 30m);

        // Act & Assert
        GetYear(goal, 2026).Should().Equal(70m);
    }

    [Fact]
    public void End_Should_MakeThisMonthTheLast()
    {
        // Arrange
        var goal = GetGoal(1200m);

        // Act
        var result = goal.End(new DateOnly(2026, 7, 10), UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(Month(7));
        GetYear(goal, 2026).Should().AllBeEquivalentTo(100m).And.HaveCount(7);
        goal.GetGoal(2026)!.Amount.Should().Be(1200m);
        goal.GetGoal(2027).Should().BeNull();
    }

    [Fact]
    public void End_Should_Fail_WhenItHasEndedOrHasNotStarted()
    {
        // Arrange
        var ended = GetGoal(1200m);
        ended.End(new DateOnly(2026, 3, 10), UpdatedOnUtc);
        var future = CreateGoal(startMonth: Month(9), today: new DateOnly(2026, 7, 10)).Value;

        // Act & Assert
        AssertFails(ended.End(new DateOnly(2026, 7, 10), UpdatedOnUtc), RecurringAmountErrors.HasEnded);
        AssertFails(future.End(new DateOnly(2026, 7, 10), UpdatedOnUtc), AnnualGoalErrors.NotStarted);
        ended.LastMonth.Should().Be(Month(3));
        future.LastMonth.Should().BeNull();
    }

    [Fact]
    public void GetGoal_Should_ReturnTheLastAmountOfTheYear()
    {
        // Arrange
        var goal = GetGoal(1200m, Month(3));
        goal.ChangeAmount(1800m, Month(7), new DateOnly(2026, 3, 10), UpdatedOnUtc);
        goal.ChangeAmount(900m, Month(2, 2027), new DateOnly(2026, 3, 10), UpdatedOnUtc);

        // Act & Assert
        goal.GetGoal(2025).Should().BeNull();
        goal.GetGoal(2026)!.Amount.Should().Be(1800m);
        goal.GetGoal(2027)!.Amount.Should().Be(900m);
    }

    // The contributions of the months in force
    private static List<decimal> GetYear(AnnualGoal goal, int year) =>
        [.. Enumerable.Range(1, 12)
            .Select(x => goal.GetContribution(Month(x, year)))
            .OfType<Money>()
            .Select(x => x.Amount)];

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
