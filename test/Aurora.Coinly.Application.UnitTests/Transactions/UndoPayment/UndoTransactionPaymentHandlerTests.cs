using Aurora.Coinly.Application.Transactions.UndoPayment;

namespace Aurora.Coinly.Application.UnitTests.Transactions.UndoPayment;

public sealed class UndoTransactionPaymentHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UndoTransactionPaymentHandler _handler;

    public UndoTransactionPaymentHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _handler = new UndoTransactionPaymentHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_LeaveItPendingAndPutTheMoneyBack_When_ItIsAPaidCreditExpense()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPaidExpense(TransactionCommandData.UserId, wallet);
        DateOnly undoneOn = TransactionCommandData.Today.AddDays(-1);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, undoneOn),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Pending);
        wallet.Balance.Amount.Should().Be(1000m);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.PaymentUndone && x.Date == undoneOn);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsNotPaid()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPaidExpense(TransactionCommandData.OtherUserId, wallet);

        // Act
        Result result = await _handler.Handle(
            new UndoTransactionPaymentCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
        transaction.IsPaid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingUndoneOn(int daysFromToday, bool isValid)
    {
        // Arrange
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        var validator = new UndoTransactionPaymentValidator(_dateTimeService);
        var command = new UndoTransactionPaymentCommand(
            Guid.NewGuid(),
            TransactionCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private Transaction SeedPaidExpense(Guid userId, Wallet wallet)
    {
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            TransactionCommandData.GetSubcategory(userId),
            TransactionCommandData.Today,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
