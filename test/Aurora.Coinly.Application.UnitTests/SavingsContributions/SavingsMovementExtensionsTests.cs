using Aurora.Coinly.Application.SavingsContributions;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions;

public sealed class SavingsMovementExtensionsTests
{
    private static readonly DateOnly March = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly Wallet _bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null, "Banco", 5000m);
    private readonly Wallet _emergency = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, initialBalance: 1000m);

    public SavingsMovementExtensionsTests()
    {
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency);
    }

    [Fact]
    public async Task Should_ShowContributedAndWithdrawnApart_When_MoneyMovesFromAndToADailyWallet()
    {
        // Arrange
        Transfer(_bank, _emergency, 300m, March);
        Transfer(_emergency, _bank, 50m, March);

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        movements.Should().Equal(
            new SavingsMovement(_emergency.Id, SavingsPurpose.EmergencyFund, Currency.Usd, 300m, 50m));
    }

    [Fact]
    public async Task Should_CountIncomes_When_TheyWereNotVoided()
    {
        // Arrange
        Transaction interest = GetIncome(12m);
        Transaction voided = GetIncome(500m);
        voided.Void(March, SavingsContributionCommandData.UtcNow);
        _dbContext.Seed(c => c.Transactions, interest, voided);

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        SavingsMovement movement = movements.Should().ContainSingle().Which;
        (movement.Contributed, movement.Withdrawn).Should().Be((12m, 0m));
    }

    [Fact]
    public async Task Should_LeaveOutWhatIsNotNewSavings()
    {
        // Arrange
        Wallet travel = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, SavingsPurpose.General, "Viajes", 100m);
        _dbContext.Seed(c => c.Wallets, _bank, _emergency, travel);
        Transfer(_emergency, travel, 200m, March);
        _emergency.AdjustBalance(new Money(900m, Currency.Usd), null, March, SavingsContributionCommandData.UtcNow);
        Transfer(_bank, _emergency, 70m, new DateOnly(2026, 4, 1));

        // Act
        List<SavingsMovement> movements = await GetMarchMovements();

        // Assert
        movements.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ExcludeWalletsOfOtherUsers()
    {
        // Arrange
        Wallet bank = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId, null, "Banco", 5000m);
        Wallet savings = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        Transfer(bank, savings, 300m, March);
        _dbContext.Seed(c => c.Wallets, bank, savings);

        // Act & Assert
        (await GetMarchMovements()).Should().BeEmpty();
    }

    private Transaction GetIncome(decimal amount) => TransactionCommandData.GetPaidTransaction(
        TransactionCommandData.GetSubcategory(SavingsContributionCommandData.UserId, TransactionType.Income),
        March,
        _emergency,
        amount);

    private static void Transfer(Wallet from, Wallet to, decimal amount, DateOnly date) =>
        from.TransferTo(to, new Money(amount, Currency.Usd), date, SavingsContributionCommandData.UtcNow)
            .IsSuccessful.Should().BeTrue();

    private Task<List<SavingsMovement>> GetMarchMovements() => _dbContext.GetSavingsMovementsAsync(
        SavingsContributionCommandData.UserId,
        DateRange.OfMonth(March),
        CancellationToken.None);
}
