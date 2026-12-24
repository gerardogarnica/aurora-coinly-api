using Aurora.Coinly.Application.Methods.GetById;

namespace Aurora.Coinly.Application.UnitTests.Methods.GetById;

public sealed class GetPaymentMethodByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetPaymentMethodByIdHandler _handler;

    public GetPaymentMethodByIdHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _handler = new GetPaymentMethodByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnMethodWithWallet_When_MethodIsImmediate()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<PaymentMethodResponse> result = await _handler.Handle(new GetPaymentMethodByIdQuery(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(PaymentMethodType.Immediate);
        result.Value.Wallet!.WalletId.Should().Be(wallet.Id);
        result.Value.Wallet.CurrencyCode.Should().Be("USD");
        result.Value.Wallet.Icon.Should().Be("landmark");
        result.Value.StatementCutoffDay.Should().BeNull();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<PaymentMethodResponse> result = await _handler.Handle(new GetPaymentMethodByIdQuery(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
    }
}
