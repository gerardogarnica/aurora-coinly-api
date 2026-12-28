using Aurora.Coinly.Application.ExpectedIncomes.Discard;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Discard;

public sealed class DiscardExpectedIncomeHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardExpectedIncomeHandler _handler;

    public DiscardExpectedIncomeHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new DiscardExpectedIncomeHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveIncome_When_ItStartedThisMonth()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(income);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.ExpectedIncomes.Received(1).Remove(income);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(income);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_IncomeBelongsToOtherUser()
    {
        // Arrange
        ExpectedIncome income = SeedIncome(ExpectedIncomeCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(income);

        // Assert
        await AssertFails(result, ExpectedIncomeErrors.NotFound);
    }

    private ExpectedIncome SeedIncome(Guid userId, int startMonth)
    {
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(
            userId,
            startMonth: ExpectedIncomeCommandData.Month(startMonth));
        _dbContext.Seed(c => c.ExpectedIncomes, income);

        return income;
    }

    private Task<Result> Discard(ExpectedIncome income) =>
        _handler.Handle(new DiscardExpectedIncomeCommand(income.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.ExpectedIncomes.DidNotReceive().Remove(Arg.Any<ExpectedIncome>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
