using Aurora.Coinly.Application.Budgets.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.Budgets.ChangeAmount;

public sealed class ChangeBudgetAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeBudgetAmountHandler _handler;

    public ChangeBudgetAmountHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new ChangeBudgetAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_BudgetIsOwn()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.GetAmount(BudgetCommandData.Month(4))!.Amount.Should().Be(400m);
        budget.GetAmount(BudgetCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.UserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_BudgetBelongsToOtherUser()
    {
        // Arrange
        Budget budget = SeedBudget(BudgetCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(budget, BudgetCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BudgetErrors.NotFound);
        budget.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Budget SeedBudget(Guid userId)
    {
        Budget budget = BudgetCommandData.GetBudget(
            BudgetCommandData.GetSubcategory(userId),
            startMonth: BudgetCommandData.Month(1));
        _dbContext.Seed(c => c.Budgets, budget);

        return budget;
    }

    private Task<Result> ChangeAmount(Budget budget, DateOnly fromMonth) =>
        _handler.Handle(new ChangeBudgetAmountCommand(budget.Id, 450m, fromMonth), CancellationToken.None);
}
