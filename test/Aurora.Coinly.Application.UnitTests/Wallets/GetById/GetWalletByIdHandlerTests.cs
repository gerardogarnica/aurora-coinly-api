using Aurora.Coinly.Application.Wallets.GetById;

namespace Aurora.Coinly.Application.UnitTests.Wallets.GetById;

public sealed class GetWalletByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetWalletByIdHandler _handler;

    public GetWalletByIdHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _handler = new GetWalletByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnWallet_When_WalletIsArchived()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m);
        wallet.Archive(WalletCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<WalletResponse> result = await _handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.WalletId.Should().Be(wallet.Id);
        result.Value.Type.Should().Be(WalletType.Savings);
        result.Value.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        result.Value.Icon.Should().Be(WalletCommandData.IconValue);
        result.Value.IsArchived.Should().BeTrue();
        result.Value.CanArchive.Should().BeFalse();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<WalletResponse> result = await _handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
    }
}
