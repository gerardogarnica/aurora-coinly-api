using Aurora.Coinly.Application.Budgets.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.Budgets.SetLastMonth;

public sealed class SetBudgetLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetBudgetLastMonthHandler _handler;

    public SetBudgetLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new SetBudgetLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_BudgetIsOwn()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(BudgetCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherBudget()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory, lastMonth: BudgetCommandData.Month(5));
        Budget nextBudget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(8));
        _dbContext.Seed(c => c.Budgets, budget, nextBudget);

        // Act
        Result result = await SetLastMonth(budget, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.AlreadyExists);
        budget.LastMonth.Should().Be(BudgetCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.UserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await SetLastMonth(budget, BudgetCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
        budget.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(Budget budget, DateOnly? lastMonth) =>
        _handler.Handle(new SetBudgetLastMonthCommand(budget.Id, lastMonth), CancellationToken.None);
}
