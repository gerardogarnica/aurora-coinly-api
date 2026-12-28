using Aurora.Coinly.Application.Transactions.Discard;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Discard;

public sealed class DiscardTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly DiscardTransactionHandler _handler;

    public DiscardTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _handler = new DiscardTransactionHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_DeleteIt_When_ItIsPlanned()
    {
        // Arrange
        Transaction transaction = GetPlanned(TransactionCommandData.UserId);
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(new DiscardTransactionCommand(transaction.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transactions.Received(1).Remove(transaction);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_DeleteNothing_When_ItIsNotPlanned()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.UserId),
            TransactionCommandData.Today);

        // Act & Assert
        await AssertNothingIsDeleted(transaction, TransactionErrors.NotPlanned);
    }

    [Fact]
    public Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser() =>
        AssertNothingIsDeleted(GetPlanned(TransactionCommandData.OtherUserId), TransactionErrors.NotFound);

    private async Task AssertNothingIsDeleted(Transaction transaction, BaseError error)
    {
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions, transaction);

        Result result = await _handler.Handle(new DiscardTransactionCommand(transaction.Id), CancellationToken.None);

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        transactions.DidNotReceive().Remove(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Transaction GetPlanned(Guid userId) => TransactionCommandData.GetPlannedTransaction(
        TransactionCommandData.GetSubcategory(userId),
        TransactionCommandData.Today.AddDays(10));
}
