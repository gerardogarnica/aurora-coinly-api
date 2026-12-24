using Aurora.Coinly.Application.Wallets.Transfer;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Transfer;

public sealed class TransferBetweenWalletsHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly TransferBetweenWalletsHandler _handler;

    public TransferBetweenWalletsHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new TransferBetweenWalletsHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveMoneyInOneSave_When_WalletsAreOwn()
    {
        // Arrange
        Wallet source = WalletCommandData.GetDailyWallet(WalletCommandData.UserId, 500m);
        Wallet destination = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        source.Balance.Amount.Should().Be(300m);
        destination.Balance.Amount.Should().Be(300m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_FundsAreInsufficient()
    {
        // Arrange
        Wallet source = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId);
        Wallet destination = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.InsufficientFunds);
        destination.Balance.Amount.Should().Be(100m);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_ReturnNotFoundError_When_OneWalletBelongsToOtherUser(bool sourceIsOwn)
    {
        // Arrange
        Wallet source = WalletCommandData.GetDailyWallet(
            sourceIsOwn ? WalletCommandData.UserId : WalletCommandData.OtherUserId,
            500m);
        Wallet destination = WalletCommandData.GetSavingsWallet(
            sourceIsOwn ? WalletCommandData.OtherUserId : WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, source, destination);

        // Act
        Result result = await _handler.Handle(GetCommand(source, destination), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        source.Balance.Amount.Should().Be(500m);
        destination.Balance.Amount.Should().Be(100m);
    }

    private static TransferBetweenWalletsCommand GetCommand(Wallet source, Wallet destination) =>
        new(source.Id, destination.Id, 200m, WalletCommandData.Today);
}
