using Aurora.Coinly.Application.UnitTests.SavingsContributions;
using Aurora.Coinly.Application.Wallets.Update;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Update;

public sealed class UpdateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateWalletHandler _handler;

    public UpdateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _dateTimeService.Today.Returns(WalletCommandData.Today);
        _handler = new UpdateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UpdateWallet_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, SavingsPurpose.LongTerm), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Name.Should().Be("Póliza");
        wallet.Purpose.Should().Be(SavingsPurpose.LongTerm);
        wallet.Icon.Value.Should().Be("piggy-bank");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(SavingsPurpose.OccasionalExpenses, 2)]
    [InlineData(SavingsPurpose.LongTerm, null)]
    public async Task Should_EndItsContributionInThePreviousMonth_When_ItIsNowForOccasionalExpenses(
        SavingsPurpose purpose,
        int? lastMonth)
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
            wallet,
            startMonth: SavingsContributionCommandData.Month(1));
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, purpose), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        contribution.LastMonth.Should().Be(lastMonth is null ? null : SavingsContributionCommandData.Month(lastMonth.Value));
    }

    [Fact]
    public async Task Should_SaveNothing_When_DomainRejectsTheData()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, SavingsPurpose.LongTerm), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.Name.Should().Be("Emergencia");
    }

    private static UpdateWalletCommand GetCommand(Guid id, SavingsPurpose? purpose) => new(
        id,
        "Póliza",
        purpose,
        false,
        "piggy-bank",
        WalletCommandData.ColorValue,
        null);
}
