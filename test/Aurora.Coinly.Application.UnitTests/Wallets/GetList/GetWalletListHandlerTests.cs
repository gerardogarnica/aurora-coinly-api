using Aurora.Coinly.Application.Wallets.GetList;

namespace Aurora.Coinly.Application.UnitTests.Wallets.GetList;

public sealed class GetWalletListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetWalletListHandler _handler;

    public GetWalletListHandlerTests()
    {
        _userContext.UserId.Returns(WalletCommandData.UserId);
        _handler = new GetWalletListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedWallets_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedWallets();

        // Act
        Result<IReadOnlyCollection<WalletSummaryResponse>> result = await _handler.Handle(new GetWalletListQuery(false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => x.Name).Should().Equal("Banco", "Emergencia");

        WalletSummaryResponse savings = result.Value.Last();
        savings.Type.Should().Be(WalletType.Savings);
        savings.Purpose.Should().Be(SavingsPurpose.EmergencyFund);
        savings.Balance.Should().Be(100m);
        savings.CanArchive.Should().BeFalse();
    }

    [Fact]
    public async Task Should_ReturnArchivedWallets_When_ArchivedAreRequested()
    {
        // Arrange
        SeedWallets();

        // Act
        Result<IReadOnlyCollection<WalletSummaryResponse>> result = await _handler.Handle(new GetWalletListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Select(x => (x.Name, x.IsArchived)).Should().Equal(
            ("Banco", false),
            ("Emergencia", false),
            ("Viaje", true));
    }

    // Two active wallets, an archived one, and one that belongs to another person
    private void SeedWallets()
    {
        Wallet trip = WalletCommandData.GetSavingsWallet(WalletCommandData.UserId, 0m, "Viaje");
        trip.Archive(WalletCommandData.UtcNow);

        _dbContext.Seed(
            c => c.Wallets,
            trip,
            WalletCommandData.GetSavingsWallet(WalletCommandData.UserId),
            WalletCommandData.GetDailyWallet(WalletCommandData.UserId),
            WalletCommandData.GetDailyWallet(WalletCommandData.OtherUserId, name: "Ajeno"));
    }
}
