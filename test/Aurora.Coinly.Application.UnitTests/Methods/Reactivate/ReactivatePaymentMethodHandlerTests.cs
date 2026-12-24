using Aurora.Coinly.Application.Methods.Reactivate;

namespace Aurora.Coinly.Application.UnitTests.Methods.Reactivate;

public sealed class ReactivatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ReactivatePaymentMethodHandler _handler;

    public ReactivatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ReactivatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReactivateMethod_When_NoWalletIsGiven()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ReactivatePaymentMethodCommand(method.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReplaceArchivedWallet_When_OtherWalletIsGiven()
    {
        // Arrange
        Wallet archivedWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, 0m);
        Wallet newWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(archivedWallet);
        method.Archive(PaymentMethodCommandData.UtcNow);
        archivedWallet.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, archivedWallet, newWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new ReactivatePaymentMethodCommand(method.Id, newWallet.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeFalse();
        method.WalletId.Should().Be(newWallet.Id);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ReactivatePaymentMethodCommand(method.Id, null), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
        method.IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet ownWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Wallet otherWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(ownWallet);
        method.Archive(PaymentMethodCommandData.UtcNow);
        _dbContext.Seed(c => c.Wallets, ownWallet, otherWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new ReactivatePaymentMethodCommand(method.Id, otherWallet.Id),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        method.IsArchived.Should().BeTrue();
    }
}
