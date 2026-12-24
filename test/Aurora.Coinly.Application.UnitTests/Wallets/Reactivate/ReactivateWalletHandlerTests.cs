using Aurora.Coinly.Application.Wallets.Reactivate;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Reactivate;

public sealed class ReactivateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ReactivateWalletHandler _handler;

    public ReactivateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new ReactivateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReactivateWallet_When_WalletIsArchived()
    {
        // Arrange
        Wallet wallet = GetArchivedWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_WalletIsActive()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsNotArchived);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = GetArchivedWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(new ReactivateWalletCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.IsArchived.Should().BeTrue();
    }

    private static Wallet GetArchivedWallet(Guid userId)
    {
        Wallet wallet = WalletCommandData.GetDailyWallet(userId, 0m);
        wallet.Archive(WalletCommandData.UtcNow);

        return wallet;
    }
}
