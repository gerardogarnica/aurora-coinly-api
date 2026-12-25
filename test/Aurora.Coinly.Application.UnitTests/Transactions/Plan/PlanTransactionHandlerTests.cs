using Aurora.Coinly.Application.Transactions.Plan;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Plan;

public sealed class PlanTransactionHandlerTests
{
    private static readonly DateOnly ExpectedDate = TransactionCommandData.Today.AddDays(10);

    private readonly DbSet<Transaction> _transactions;
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly PlanTransactionHandler _handler;

    public PlanTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _transactions = _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new PlanTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveNoMoney_When_IncomeIsPlanned()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(TransactionType.Income, subcategory.Id, null, wallet.Id);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Id == result.Value &&
            x.Status == TransactionStatus.Planned &&
            x.WalletId == wallet.Id &&
            x.TransactionDate == ExpectedDate &&
            x.DomainEvents.Count == 0));
        wallet.Balance.Amount.Should().Be(1000m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public async Task Should_Succeed_When_ThereIsNoMethodOrWalletYet(TransactionType type)
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(type);

        // Act
        Result<Guid> result = await Handle(type, subcategory.Id, null, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundErrors_When_SomethingBelongsToOtherUser()
    {
        // Arrange
        Guid ownId = SeedSubcategory(TransactionType.Expense).Id;
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> withMethod = await Handle(TransactionType.Expense, ownId, method.Id, null);
        Result<Guid> withWallet = await Handle(TransactionType.Income, ownId, null, wallet.Id);
        Guid foreignId = SeedSubcategory(TransactionType.Expense, TransactionCommandData.OtherUserId).Id;
        Result<Guid> withSubcategory = await Handle(TransactionType.Expense, foreignId, null, null);

        // Assert
        withMethod.Error.Should().Be(PaymentMethodErrors.NotFound);
        withWallet.Error.Should().Be(WalletErrors.NotFound);
        withSubcategory.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
        _transactions.DidNotReceive().Add(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result<Guid>> Handle(TransactionType type, Guid subcategoryId, Guid? paymentMethodId, Guid? walletId) =>
        _handler.Handle(
            new PlanTransactionCommand(
                type,
                subcategoryId,
                paymentMethodId,
                walletId,
                TransactionCommandData.Description,
                ExpectedDate,
                "USD",
                25m,
                null),
            CancellationToken.None);

    private Subcategory SeedSubcategory(TransactionType type, Guid? userId = null)
    {
        Subcategory subcategory = TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);

        return subcategory;
    }
}
