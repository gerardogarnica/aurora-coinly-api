using Aurora.Coinly.Application.AnnualGoals.End;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.End;

public sealed class EndAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly EndAnnualGoalHandler _handler;

    public EndAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new EndAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_EndThisMonth_When_GoalIsOwn()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, AnnualGoalCommandData.Month(1));

        // Act
        Result result = await End(goal);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItHasNotStarted()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, AnnualGoalCommandData.Month(4));

        // Act
        Result result = await End(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_GoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId, AnnualGoalCommandData.Month(1));

        // Act
        Result result = await End(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotFound);
        goal.LastMonth.Should().BeNull();
    }

    private AnnualGoal SeedGoal(Guid userId, DateOnly startMonth)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: startMonth);
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> End(AnnualGoal goal) =>
        _handler.Handle(new EndAnnualGoalCommand(goal.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
