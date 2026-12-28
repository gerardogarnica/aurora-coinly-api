using Aurora.Coinly.Application.Transactions.Void;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Void;

public sealed class VoidTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly VoidTransactionHandler _handler;

    public VoidTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _handler = new VoidTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task Should_PutTheMoneyBack_When_ItIsPaid(TransactionType type)
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = SeedPaid(type, TransactionCommandData.UserId, wallet);
        DateOnly voidedOn = TransactionCommandData.Today.AddDays(-1);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, voidedOn),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Voided);
        wallet.Balance.Amount.Should().Be(1000m);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Date == voidedOn);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsPlanned()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.IsPlanned);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPaid(TransactionType.Expense, TransactionCommandData.OtherUserId, wallet);

        // Act
        Result result = await _handler.Handle(
            new VoidTransactionCommand(transaction.Id, TransactionCommandData.Today),
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.NotFound);
        transaction.IsPaid.Should().BeTrue();
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingVoidedOn(int daysFromToday, bool isValid)
    {
        // Arrange
        var validator = new VoidTransactionValidator(_dateTimeService);
        var command = new VoidTransactionCommand(Guid.NewGuid(), TransactionCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        validator.Validate(command).IsValid.Should().Be(isValid);
    }

    private async Task AssertNothingIsSaved(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPaid(TransactionType type, Guid userId, Wallet wallet)
    {
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            TransactionCommandData.GetSubcategory(userId, type),
            TransactionCommandData.Today,
            wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        return transaction;
    }
}
