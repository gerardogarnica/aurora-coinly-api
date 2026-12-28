using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.SavingsContributions;

public class SavingsContributionTests : BaseTest
{
    private static readonly DateOnly StartMonth = new(2026, 3, 1);
    private static readonly DateOnly LastMonth = new(2026, 9, 1);
    private static readonly DateOnly Today = new(2026, 3, 15);
    private static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_SetProperties_InTheCurrencyOfTheWallet()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet(Money.Zero(Currency.Eur));

        // Act
        var result = CreateContribution(wallet);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var contribution = result.Value;
        contribution.UserId.Should().Be(wallet.UserId);
        contribution.WalletId.Should().Be(wallet.Id);
        contribution.Wallet.Should().BeSameAs(wallet);
        contribution.StartMonth.Should().Be(StartMonth);
        contribution.LastMonth.Should().Be(LastMonth);
        contribution.GetAmount(StartMonth).Should().Be(new Money(400m, Currency.Eur));
        contribution.CreatedOnUtc.Should().Be(UtcNow);
    }

    [Theory]
    [InlineData(SavingsPurpose.EmergencyFund, true)]
    [InlineData(SavingsPurpose.SpecificGoal, true)]
    [InlineData(SavingsPurpose.LongTerm, true)]
    [InlineData(SavingsPurpose.General, true)]
    [InlineData(SavingsPurpose.OccasionalExpenses, false)]
    public void Create_Should_DependOnThePurposeOfTheWallet(SavingsPurpose purpose, bool isAllowed)
    {
        // Arrange
        var wallet = WalletData.CreateWallet(WalletType.Savings, purpose, Money.Zero(Currency.Usd), false).Value;

        // Act
        var result = CreateContribution(wallet);

        // Assert
        result.IsSuccessful.Should().Be(isAllowed);
        result.Error.Should().Be(isAllowed ? BaseError.None : SavingsContributionErrors.WalletNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        // Arrange
        var archived = WalletData.GetSavingsWallet(Money.Zero(Currency.Usd));
        archived.Archive(UtcNow);

        // Act & Assert
        AssertFails(CreateContribution(WalletData.GetWallet()), SavingsContributionErrors.WalletNotAllowed);
        AssertFails(CreateContribution(archived), WalletErrors.IsArchived);
        AssertFails(CreateContribution(WalletData.GetSavingsWallet(), 0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(
            CreateContribution(WalletData.GetSavingsWallet(), startMonth: StartMonth.AddMonths(-1)),
            RecurringAmountErrors.MonthInPast);
    }

    [Fact]
    public void ChangeAmount_Should_Fail_WhenWalletNoLongerAdmitsIt()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet(Money.Zero(Currency.Usd));
        var contribution = CreateContribution(wallet).Value;
        wallet.Archive(UtcNow);

        // Act
        var result = contribution.ChangeAmount(500m, StartMonth, Today, UtcNow);

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
        contribution.GetAmount(StartMonth)!.Amount.Should().Be(400m);
    }

    private static Result<SavingsContribution> CreateContribution(
        Wallet wallet,
        decimal amount = 400m,
        DateOnly? startMonth = null) => SavingsContribution.Create(
            wallet.UserId,
            wallet,
            amount,
            startMonth ?? StartMonth,
            LastMonth,
            Today,
            UtcNow);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
