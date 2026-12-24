using Aurora.Coinly.Application.Methods.Create;

namespace Aurora.Coinly.Application.UnitTests.Methods.Create;

public sealed class CreatePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreatePaymentMethodHandler _handler;

    public CreatePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new CreatePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_CreateImmediateMethod_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetImmediateCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x =>
            x.Type == PaymentMethodType.Immediate &&
            x.WalletId == wallet.Id &&
            x.UserId == PaymentMethodCommandData.UserId));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CreateCreditMethod_When_DaysAreGiven()
    {
        // Arrange
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x =>
            x.Type == PaymentMethodType.Credit &&
            x.WalletId == null &&
            x.BillingCycle!.StatementCutoffDay == PaymentMethodCommandData.StatementCutoffDay &&
            x.BillingCycle.SuggestedPaymentDay == PaymentMethodCommandData.SuggestedPaymentDay));
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.PaymentMethods);

        // Act
        Result<Guid> result = await _handler.Handle(GetImmediateCommand(wallet.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SetAsDefault_When_MethodIsTheFirst()
    {
        // Arrange
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods);

        // Act
        await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => x.IsDefault));
    }

    [Fact]
    public async Task Should_NotSetAsDefault_When_AllMethodsAreArchived()
    {
        // Arrange
        PaymentMethod archived = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        archived.Archive(PaymentMethodCommandData.UtcNow);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods, archived);

        // Act
        await _handler.Handle(GetCreditCommand(), CancellationToken.None);

        // Assert
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => !x.IsDefault));
    }

    [Fact]
    public async Task Should_ReplaceDefaultMethod_When_DefaultIsRequested()
    {
        // Arrange
        PaymentMethod current = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        DbSet<PaymentMethod> methods = _dbContext.Seed(c => c.PaymentMethods, current);

        // Act
        await _handler.Handle(GetCreditCommand(true), CancellationToken.None);

        // Assert
        current.IsDefault.Should().BeFalse();
        methods.Received(1).Add(Arg.Is<PaymentMethod>(x => x.IsDefault));
    }

    private static CreatePaymentMethodCommand GetImmediateCommand(Guid walletId) => new(
        "Débito",
        false,
        PaymentMethodType.Immediate,
        walletId,
        null,
        null,
        null);

    private static CreatePaymentMethodCommand GetCreditCommand(bool isDefault = false) => new(
        "Visa",
        isDefault,
        PaymentMethodType.Credit,
        null,
        PaymentMethodCommandData.StatementCutoffDay,
        PaymentMethodCommandData.SuggestedPaymentDay,
        null);
}
