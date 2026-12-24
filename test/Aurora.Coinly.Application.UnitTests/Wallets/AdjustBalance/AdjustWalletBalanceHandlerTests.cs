using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Application.UnitTests.Wallets.AdjustBalance;

public sealed class AdjustWalletBalanceHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly AdjustWalletBalanceHandler _handler;

    public AdjustWalletBalanceHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _handler = new AdjustWalletBalanceHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AdjustBalance_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 85m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Amount.Should().Be(85m);
        wallet.Operations.Should().Contain(x =>
            x.Type == WalletHistoryType.Adjustment &&
            x.Amount.Amount == -15m &&
            x.Date == WalletCommandData.Today &&
            x.Description == "Gastos menores sin registrar");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_BalanceIsTheSame()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 100m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceUnchanged);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result result = await _handler.Handle(GetCommand(wallet.Id, 85m), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        wallet.Balance.Amount.Should().Be(100m);
    }

    private static AdjustWalletBalanceCommand GetCommand(Guid id, decimal balance) =>
        new(id, balance, WalletCommandData.Today, "Gastos menores sin registrar");
}
