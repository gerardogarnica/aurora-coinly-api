using Aurora.Coinly.Application.AnnualGoals.Discard;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Discard;

public sealed class DiscardAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardAnnualGoalHandler _handler;

    public DiscardAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new DiscardAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveAnnualGoal_When_ItStartedThisMonth()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(goal);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Remove(goal);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(goal);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_AnnualGoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(goal);

        // Assert
        await AssertFails(result, AnnualGoalErrors.NotFound);
    }

    private AnnualGoal SeedGoal(Guid userId, int startMonth)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: AnnualGoalCommandData.Month(startMonth));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> Discard(AnnualGoal goal) =>
        _handler.Handle(new DiscardAnnualGoalCommand(goal.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.AnnualGoals.DidNotReceive().Remove(Arg.Any<AnnualGoal>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
