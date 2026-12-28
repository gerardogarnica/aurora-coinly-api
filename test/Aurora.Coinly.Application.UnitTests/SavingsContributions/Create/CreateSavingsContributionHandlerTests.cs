using Aurora.Coinly.Application.SavingsContributions.Create;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Create;

public sealed class CreateSavingsContributionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateSavingsContributionHandler _handler;

    public CreateSavingsContributionHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _dbContext.Seed(c => c.SavingsContributions);
        _handler = new CreateSavingsContributionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddContribution_When_WalletHasNone()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.SavingsContributions.Received(1).Add(Arg.Is<SavingsContribution>(x =>
            x.Id == result.Value &&
            x.UserId == SavingsContributionCommandData.UserId &&
            x.WalletId == wallet.Id &&
            x.GetAmount(SavingsContributionCommandData.Month(3)) == new Money(250m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlap()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.SavingsContributions, SavingsContributionCommandData.GetContribution(wallet));

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, SavingsContributionErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_WalletIsForDailyUse()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId, null);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, SavingsContributionErrors.WalletNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Create(wallet.Id);

        // Assert
        await AssertFails(result, WalletErrors.NotFound);
    }

    private Task<Result<Guid>> Create(Guid walletId) => _handler.Handle(
        new CreateSavingsContributionCommand(walletId, 250m, SavingsContributionCommandData.Month(3), null),
        CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
