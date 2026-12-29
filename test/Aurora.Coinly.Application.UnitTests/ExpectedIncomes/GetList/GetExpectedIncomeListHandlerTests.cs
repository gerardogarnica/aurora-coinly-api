using Aurora.Coinly.Application.ExpectedIncomes.GetList;

namespace Aurora.Coinly.Application.UnitTests.ExpectedIncomes.GetList;

public sealed class GetExpectedIncomeListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetExpectedIncomeListHandler _handler;

    public GetExpectedIncomeListHandlerTests()
    {
        _userContext.UserId.Returns(ExpectedIncomeCommandData.UserId);
        _handler = new GetExpectedIncomeListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ShowTheAmountOfThatMonth_When_ItIsInForce()
    {
        // Arrange: 2500 from March and 2700 from May; the euros end in April
        ExpectedIncome income = ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.UserId, 2500m);
        income.ChangeAmount(
            2700m,
            ExpectedIncomeCommandData.Month(5),
            ExpectedIncomeCommandData.Today,
            ExpectedIncomeCommandData.UtcNow);
        _dbContext.Seed(
            c => c.ExpectedIncomes,
            income,
            ExpectedIncomeCommandData.GetIncome(
                ExpectedIncomeCommandData.UserId,
                100m,
                lastMonth: ExpectedIncomeCommandData.Month(4),
                currencyCode: "EUR"),
            ExpectedIncomeCommandData.GetIncome(ExpectedIncomeCommandData.OtherUserId));

        // Act & Assert
        (await GetAmounts(2)).Should().BeEmpty();
        (await GetAmounts(4)).Should().Equal(("EUR", 100m), ("USD", 2500m));
        (await GetAmounts(5)).Should().Equal(("USD", 2700m));
        (await GetMonth(5)).Single().Amounts.Should().Equal(
            new ExpectedIncomeAmountResponse(ExpectedIncomeCommandData.Month(3), 2500m),
            new ExpectedIncomeAmountResponse(ExpectedIncomeCommandData.Month(5), 2700m));
    }

    private async Task<IEnumerable<(string Currency, decimal Amount)>> GetAmounts(int month) =>
        (await GetMonth(month)).Select(x => (x.Currency, x.Amount));

    private async Task<IReadOnlyCollection<ExpectedIncomeSummaryResponse>> GetMonth(int month) => (await _handler.Handle(
        new GetExpectedIncomeListQuery(new DateOnly(2026, month, 15)),
        CancellationToken.None)).Value;
}
