using Aurora.Coinly.Application.Transactions.GetById;

namespace Aurora.Coinly.Application.UnitTests.Transactions.GetById;

public sealed class GetTransactionByIdHandlerTests
{
    private static readonly DateOnly Day = new(2026, 3, 10);

    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly GetTransactionByIdHandler _handler;

    public GetTransactionByIdHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _handler = new GetTransactionByIdHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReturnIt_When_ItIsVoided()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(subcategory, Day, wallet);
        transaction.Void(TransactionCommandData.Today, TransactionCommandData.UtcNow);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Status.Should().Be(TransactionStatus.Voided);
        result.Value.Category.SubcategoryId.Should().Be(subcategory.Id);
        result.Value.PaymentMethod!.PaymentMethodId.Should().Be(transaction.PaymentMethodId!.Value);
        result.Value.Wallet!.WalletId.Should().Be(wallet.Id);
        result.Value.IsOverdue.Should().BeFalse();
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public async Task Should_FlagIt_When_ItsExpectedDatePassed(int marchDay, bool isOverdue)
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPlannedTransaction(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            Day);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, new DateOnly(2026, 3, marchDay)),
            CancellationToken.None);

        // Assert
        result.Value.IsOverdue.Should().Be(isOverdue);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId),
            Day);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result<TransactionResponse> result = await _handler.Handle(
            new GetTransactionByIdQuery(transaction.Id, null),
            CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }
}
