using Aurora.Coinly.Application.AnnualGoals.GetList;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetList;

public sealed class GetAnnualGoalListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetAnnualGoalListHandler _handler;

    public GetAnnualGoalListHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetAnnualGoalListHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(900, 300)]
    [InlineData(1500, -300)]
    public async Task Should_ReturnSpentAndRemaining_When_ThereArePurchases(int spent, int remaining)
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), spent),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2025, 12, 31), 9m));

        // Act
        AnnualGoalSummaryResponse response = (await GetYear(2026)).Should().ContainSingle().Which;

        // Assert: buying doesn't change the contributions
        response.AnnualGoalId.Should().Be(goal.Id);
        response.CategoryName.Should().Be("Ocio");
        response.SubcategoryName.Should().Be("Viajes");
        (response.Goal, response.Spent, response.Remaining).Should().Be((1200m, spent, remaining));
        response.Contributions.Should().HaveCount(12).And.OnlyContain(x => x.Amount == 100m);
    }

    [Fact]
    public async Task Should_CountUntilItsLastMonth_When_ItHasEnded()
    {
        // Arrange: it starts in February and ends in March
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory, startMonth: AnnualGoalCommandData.Month(2));
        goal.End(AnnualGoalCommandData.Today, AnnualGoalCommandData.UtcNow);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 1, 5), 10m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 31), 20m),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 4, 1), 40m));

        // Act
        AnnualGoalSummaryResponse response = (await GetYear(2026)).Single();

        // Assert
        response.Spent.Should().Be(30m);
        response.Contributions.Select(x => x.Month).Should().Equal(
            AnnualGoalCommandData.Month(2),
            AnnualGoalCommandData.Month(3));
        (await GetYear(2027)).Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ExcludeGoalsOfOtherUsersAndOtherYears()
    {
        // Arrange
        _dbContext.Seed(
            c => c.AnnualGoals,
            AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId)),
            AnnualGoalCommandData.GetAnnualGoal(
                AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId),
                startMonth: AnnualGoalCommandData.Month(1, 2027)));

        // Act & Assert
        (await GetYear(2026)).Should().BeEmpty();
        (await GetYear(2027)).Should().ContainSingle();
    }

    private async Task<IReadOnlyCollection<AnnualGoalSummaryResponse>> GetYear(int year) =>
        (await _handler.Handle(new GetAnnualGoalListQuery(year), CancellationToken.None)).Value;
}
