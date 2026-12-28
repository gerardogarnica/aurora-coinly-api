using Aurora.Coinly.Application.Budgets.Discard;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Discard;

public sealed class DiscardBudgetHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardBudgetHandler _handler;

    public DiscardBudgetHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new DiscardBudgetHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveBudget_When_ItStartedThisMonth()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(budget);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Budgets.Received(1).Remove(budget);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(budget);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(budget);

        // Assert
        await AssertFails(result, BudgetErrors.NotFound);
    }

    private Budget SeedBudget(Guid userId, int startMonth)
    {
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(userId),
            startMonth: BudgetCommandData.Month(startMonth));
        _dbContext.Seed(c => c.Budgets, budget);

        return budget;
    }

    private Task<Result> Discard(Budget budget) =>
        _handler.Handle(new DiscardBudgetCommand(budget.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.Budgets.DidNotReceive().Remove(Arg.Any<Budget>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
