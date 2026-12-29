using Aurora.Coinly.Application.AnnualGoals.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.ChangeAmount;

public sealed class ChangeAnnualGoalAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeAnnualGoalAmountHandler _handler;

    public ChangeAnnualGoalAmountHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new ChangeAnnualGoalAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_AnnualGoalIsOwn()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.GetAmount(AnnualGoalCommandData.Month(4))!.Amount.Should().Be(1200m);
        goal.GetAmount(AnnualGoalCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.UserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_AnnualGoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = SeedGoal(AnnualGoalCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(goal, AnnualGoalCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(AnnualGoalErrors.NotFound);
        goal.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private AnnualGoal SeedGoal(Guid userId)
    {
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(
            AnnualGoalCommandData.GetSubcategory(userId),
            startMonth: AnnualGoalCommandData.Month(1));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        return goal;
    }

    private Task<Result> ChangeAmount(AnnualGoal goal, DateOnly fromMonth) =>
        _handler.Handle(new ChangeAnnualGoalAmountCommand(goal.Id, 450m, fromMonth), CancellationToken.None);
}
