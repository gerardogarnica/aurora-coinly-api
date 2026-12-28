using Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.SetLastMonth;

public sealed class SetExpectedIncomeLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetExpectedIncomeLastMonthHandler _handler;

    public SetExpectedIncomeLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new SetExpectedIncomeLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_IncomeIsOwn()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        income.LastMonth.Should().Be(ExpectedIncomeCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherIncome()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, lastMonth: ExpectedIncomeCommandData.Month(5));
        ExpectedIncome nextIncome = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, startMonth: ExpectedIncomeCommandData.Month(8));
        _dbContext.Seed(c => c.ExpectedIncomes, income, nextIncome);

        // Act
        Result result = await SetLastMonth(income, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.AlreadyExists);
        income.LastMonth.Should().Be(ExpectedIncomeCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId);
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        // Act
        Result result = await SetLastMonth(income, ExpectedIncomeCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.NotFound);
        income.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(ExpectedIncome income, DateOnly? lastMonth) =>
        _handler.Handle(new SetExpectedIncomeLastMonthCommand(income.Id, lastMonth), CancellationToken.None);
}
