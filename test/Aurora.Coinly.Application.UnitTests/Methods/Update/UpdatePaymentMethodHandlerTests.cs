using Aurora.Coinly.Application.Methods.Update;

namespace Aurora.Coinly.Application.UnitTests.Methods.Update;

public sealed class UpdatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdatePaymentMethodHandler _handler;

    public UpdatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new UpdatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UpdateBillingCycle_When_MethodIsCredit()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Visa Oro", null, 10, 25, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.Name.Should().Be("Visa Oro");
        method.BillingCycle.Should().Be(BillingCycle.Create(10, 25).Value);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Visa Oro", null, 10, 25, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet ownWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Wallet otherWallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(ownWallet);
        _dbContext.Seed(c => c.Wallets, ownWallet, otherWallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(
            new UpdatePaymentMethodCommand(method.Id, "Débito", otherWallet.Id, null, null, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        method.WalletId.Should().Be(ownWallet.Id);
    }
}
