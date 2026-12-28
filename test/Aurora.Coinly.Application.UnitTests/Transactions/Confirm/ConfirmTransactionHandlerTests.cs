using Aurora.Coinly.Application.Transactions.Confirm;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Confirm;

public sealed class ConfirmTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ConfirmTransactionHandler _handler;

    public ConfirmTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new ConfirmTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_UseThePlannedWallet_When_NoOtherIsGiven()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPlanned(TransactionType.Income, wallet: wallet);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentDate.Should().Be(TransactionCommandData.Today);
        wallet.Balance.Amount.Should().Be(1025m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_UseTheGivenMethod_When_ItIsOther()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Transaction transaction = SeedPlanned(
            TransactionType.Expense,
            PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId));
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await Handle(transaction.Id, method.Id, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(method.Id);
        wallet.Balance.Amount.Should().Be(975m);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItCannotBeConfirmed()
    {
        // Arrange
        Transaction transaction = SeedPlanned(TransactionType.Expense);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        await AssertNothingIsSaved(transaction, result, TransactionErrors.PaymentMethodRequired);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = SeedPlanned(TransactionType.Expense, userId: TransactionCommandData.OtherUserId);

        // Act
        Result result = await Handle(transaction.Id, null, null);

        // Assert
        await AssertNothingIsSaved(transaction, result, TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TheNewMethodOrWalletBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Transaction expense = SeedPlanned(TransactionType.Expense);
        Result withMethod = await Handle(expense.Id, method.Id, null);
        Transaction income = SeedPlanned(TransactionType.Income);
        Result withWallet = await Handle(income.Id, null, wallet.Id);

        // Assert
        await AssertNothingIsSaved(expense, withMethod, PaymentMethodErrors.NotFound);
        await AssertNothingIsSaved(income, withWallet, WalletErrors.NotFound);
    }

    [Theory]
    [InlineData(0, 25, true)]
    [InlineData(-30, 25, true)]
    [InlineData(1, 25, false)]
    [InlineData(0, 0, false)]
    public void Should_RejectFutureDatesAndEmptyAmounts_When_Validating(int daysFromToday, int amount, bool isValid)
    {
        // Arrange
        var validator = new ConfirmTransactionValidator(_dateTimeService);
        var command = new ConfirmTransactionCommand(
            Guid.NewGuid(),
            TransactionCommandData.Today.AddDays(daysFromToday),
            amount,
            null,
            null);

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private Task<Result> Handle(Guid id, Guid? paymentMethodId, Guid? walletId) => _handler.Handle(
        new ConfirmTransactionCommand(id, TransactionCommandData.Today, 25m, paymentMethodId, walletId),
        CancellationToken.None);

    private async Task AssertNothingIsSaved(Transaction transaction, Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        transaction.Status.Should().Be(TransactionStatus.Planned);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPlanned(
        TransactionType type,
        PaymentMethod? paymentMethod = null,
        Wallet? wallet = null,
        Guid? userId = null)
    {
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type),
            TransactionCommandData.Today.AddDays(10),
            paymentMethod,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
