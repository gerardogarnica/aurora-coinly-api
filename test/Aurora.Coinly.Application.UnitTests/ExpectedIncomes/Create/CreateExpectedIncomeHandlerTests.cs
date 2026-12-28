using Aurora.Coinly.Application.ExpectedIncomes.Create;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.Create;

public sealed class CreateExpectedIncomeHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateExpectedIncomeHandler _handler;

    public CreateExpectedIncomeHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _dateTimeService.UtcNow.Returns(ExpectedIncomeCommandData.UtcNow);
        _dateTimeService.Today.Returns(ExpectedIncomeCommandData.Today);
        _handler = new CreateExpectedIncomeHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddIncome_When_TheOthersAreInOtherCurrencyOrOfOtherUser()
    {
        // Arrange
        _dbContext.Seed(
            c => c.ExpectedIncomes,
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, currencyCode: "EUR"),
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId));

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(3));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.ExpectedIncomes.Received(1).Add(Arg.Is<ExpectedIncome>(x =>
            x.Id == result.Value &&
            x.UserId == ExpectedIncomeCommandData.UserId &&
            x.GetAmount(ExpectedIncomeCommandData.Month(3)) == new Money(2500m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlapInTheSameCurrency()
    {
        // Arrange
        _dbContext.Seed(c => c.ExpectedIncomes, ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId));

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(3));

        // Assert
        await AssertFails(result, ExpectedIncomeErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        _dbContext.Seed(c => c.ExpectedIncomes);

        // Act
        Result<Guid> result = await Create(ExpectedIncomeCommandData.Month(2));

        // Assert
        await AssertFails(result, RecurringAmountErrors.MonthInPast);
    }

    private Task<Result<Guid>> Create(DateOnly startMonth) =>
        _handler.Handle(new CreateExpectedIncomeCommand("USD", 2500m, startMonth, null), CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
