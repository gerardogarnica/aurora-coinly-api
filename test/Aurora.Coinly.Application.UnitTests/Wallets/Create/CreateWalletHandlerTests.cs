using Aurora.Coinly.Application.Wallets.Create;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Create;

public sealed class CreateWalletHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DbSet<Wallet> _wallets;
    private readonly CreateWalletHandler _handler;

    public CreateWalletHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _dateTimeService.UtcNow.Returns(WalletCommandData.UtcNow);
        _wallets = _dbContext.Seed(c => c.Wallets);
        _handler = new CreateWalletHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Theory]
    [InlineData(WalletType.Daily, null)]
    [InlineData(WalletType.Savings, SavingsPurpose.EmergencyFund)]
    public async Task Should_AddWallet_When_DataIsValid(WalletType type, SavingsPurpose? purpose)
    {
        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(type, purpose), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _wallets.Received(1).Add(Arg.Is<Wallet>(x =>
            x.Id == result.Value &&
            x.UserId == WalletCommandData.UserId &&
            x.Type == type &&
            x.Purpose == purpose &&
            x.Balance == new Money(500m, Currency.Usd) &&
            x.Icon.Value == WalletCommandData.IconValue));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_DomainRejectsTheData()
    {
        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(WalletType.Savings, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        _wallets.DidNotReceive().Add(Arg.Any<Wallet>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static CreateWalletCommand GetCommand(WalletType type, SavingsPurpose? purpose) => new(
        "Banco",
        "USD",
        500m,
        type,
        purpose,
        false,
        WalletCommandData.IconValue,
        WalletCommandData.ColorValue,
        null,
        WalletCommandData.Today);
}
