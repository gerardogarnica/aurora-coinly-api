using Aurora.Coinly.Application.SavingsContributions.GetList;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.GetList;

public sealed class GetSavingsContributionListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetSavingsContributionListHandler _handler;

    public GetSavingsContributionListHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetSavingsContributionListHandler(_dbContext, _userContext);
    }

    [Theory]
    [InlineData(300, 100)]
    [InlineData(450, -50)]
    public async Task Should_CompareWhatWasExpectedWithWhatWasContributed(int contributed, int remaining)
    {
        // Arrange
        Wallet bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null, "Banco", 5000m);
        Wallet emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        Transfer(bank, emergency, contributed);
        Transfer(emergency, bank, 50m);
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(emergency);
        _dbContext.Seed(c => c.Wallets, bank, emergency);
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        MonthlyContributionsResponse response = await GetMonth(3);

        // Assert
        SavingsContributionSummaryResponse summary = response.Contributions.Should().ContainSingle().Which;
        summary.SavingsContributionId.Should().Be(contribution.Id);
        summary.Wallet.Name.Should().Be("Emergencia");
        summary.Wallet.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        (summary.Amount, summary.Contributed, summary.Remaining, summary.Withdrawn)
            .Should().Be((400m, contributed, remaining, 50m));
        response.Totals.Should().Equal(new SavingsContributionTotalResponse("USD", 400m, contributed, remaining, 50m));
    }

    [Fact]
    public async Task Should_AddUpByCurrencyWithTheAmountOfThatMonth()
    {
        // Arrange
        Wallet emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        Wallet investment = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.LongTerm, "Inversión");
        Wallet euros = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.General, "Euros", currencyCode: "EUR");
        SavingsContribution first = SavingsContributionCommandData.GetContribution(emergency);
        first.ChangeAmount(
            500m,
            SavingsContributionCommandData.Month(5),
            SavingsContributionCommandData.Today,
            SavingsContributionCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, emergency, investment, euros);
        _dbContext.Seed(
            c => c.SavingsContributions,
            first,
            SavingsContributionCommandData.GetContribution(investment, 250m, lastMonth: SavingsContributionCommandData.Month(5)),
            SavingsContributionCommandData.GetContribution(euros, 30m));

        // Act & Assert
        (await GetTotals(2)).Should().BeEmpty();
        (await GetTotals(4)).Should().Equal(("EUR", 30m), ("USD", 650m));
        (await GetTotals(5)).Should().Equal(("EUR", 30m), ("USD", 750m));
        (await GetTotals(6)).Should().Equal(("EUR", 30m), ("USD", 500m));
    }

    [Fact]
    public async Task Should_ExcludeContributionsOfOtherUsers()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(wallet));

        // Act & Assert
        (await GetMonth(3)).Contributions.Should().BeEmpty();
    }

    private static void Transfer(Wallet from, Wallet to, decimal amount) => from.TransferTo(
        to,
        new Money(amount, Currency.Usd),
        SavingsContributionCommandData.Today,
        SavingsContributionCommandData.UtcNow);

    private async Task<IEnumerable<(string Currency, decimal Amount)>> GetTotals(int month) =>
        (await GetMonth(month)).Totals.Select(x => (x.Currency, x.Amount));

    private async Task<MonthlyContributionsResponse> GetMonth(int month) => (await _handler.Handle(
        new GetSavingsContributionListQuery(new DateOnly(2026, month, 15)),
        CancellationToken.None)).Value;
}
