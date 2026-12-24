using Aurora.Coinly.Application.Wallets.Archive;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Archive;

public sealed class ArchiveWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveWalletHandler _handler;

    public ArchiveWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new ArchiveWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveWallet_When_BalanceIsZero()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
        wallet.ArchivedOnUtc.Should().Be(WalletCommandData.UtcNow);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_BalanceIsNotZero()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.OtherUserId, 0m);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ArchiveWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.IsArchived.Should().BeFalse();
    }
}
