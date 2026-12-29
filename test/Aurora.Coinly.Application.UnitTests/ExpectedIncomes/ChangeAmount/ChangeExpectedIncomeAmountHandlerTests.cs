using Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.ChangeAmount;

public sealed class ChangeExpectedIncomeAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeExpectedIncomeAmountHandler _handler;

    public ChangeExpectedIncomeAmountHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new ChangeExpectedIncomeAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_IncomeIsOwn()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        income.GetAmount(ExpectedIncomeCommandData.Month(4))!.Amount.Should().Be(400m);
        income.GetAmount(ExpectedIncomeCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(income, ExpectedIncomeCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ExpectedIncomeErrors.NotFound);
        income.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private ExpectedIncome SeedIncome(Guid userId)
    {
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(
            userId,
            startMonth: ExpectedIncomeCommandData.Month(1));
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        return income;
    }

    private Task<Result> ChangeAmount(ExpectedIncome income, DateOnly fromMonth) =>
        _handler.Handle(new ChangeExpectedIncomeAmountCommand(income.Id, 450m, fromMonth), CancellationToken.None);
}
