using Aurora.Coinly.Application.Transactions.Create;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Create;

public sealed class CreateTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DbSet<Transaction> _transactions;
    private readonly CreateTransactionHandler _handler;

    public CreateTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _transactions = _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new CreateTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_PayFromTheWalletOfTheMethod_When_ExpenseIsImmediate()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Id == result.Value &&
            x.UserId == TransactionCommandData.UserId &&
            x.IsPaid &&
            x.WalletId == wallet.Id &&
            x.PaymentDate == TransactionCommandData.Today));
        wallet.Balance.Amount.Should().Be(975m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_LeaveItPending_When_ExpenseIsOnCredit()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Status == TransactionStatus.Pending &&
            x.WalletId == null &&
            x.MaxPaymentDate == new DateOnly(2026, 4, 5)));
    }

    [Fact]
    public async Task Should_DepositInTheWallet_When_ItIsAnIncome()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(GetIncome(subcategory.Id, wallet.Id));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _transactions.Received(1).Add(Arg.Is<Transaction>(x => x.IsPaid && x.WalletId == wallet.Id));
        wallet.Balance.Amount.Should().Be(1025m);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ThereAreNoFunds()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId, initialBalance: 10m);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        await AssertNothingIsSaved(result, WalletErrors.InsufficientFunds);
    }

    [Fact]
    public async Task Should_SaveNothing_When_ExpenseHasNoPaymentMethod()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, null));

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.PaymentMethodRequired);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryRequiredError_When_IdIsTheOneOfTheCategory()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.CategoryId, null));

        // Assert
        await AssertNothingIsSaved(result, CategoryErrors.SubcategoryRequired);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Should_ReturnSubcategoryNotFoundError_When_ItBelongsToOtherUser(bool useCategoryId)
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense, TransactionCommandData.OtherUserId);

        // Act
        Result<Guid> result = await Handle(GetExpense(useCategoryId ? subcategory.CategoryId : subcategory.Id, null));

        // Assert
        await AssertNothingIsSaved(result, CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnPaymentMethodNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Expense);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await Handle(GetExpense(subcategory.Id, method.Id));

        // Assert
        await AssertNothingIsSaved(result, PaymentMethodErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.OtherUserId);
        Subcategory subcategory = SeedSubcategory(TransactionType.Income);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result<Guid> result = await Handle(GetIncome(subcategory.Id, wallet.Id));

        // Assert
        await AssertNothingIsSaved(result, WalletErrors.NotFound);
        wallet.Balance.Amount.Should().Be(1000m);
    }

    private Task<Result<Guid>> Handle(CreateTransactionCommand command) =>
        _handler.Handle(command, CancellationToken.None);

    private async Task AssertNothingIsSaved(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _transactions.DidNotReceive().Add(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Subcategory SeedSubcategory(TransactionType type, Guid? userId = null)
    {
        Subcategory subcategory = TransactionCommandData.GetSubcategory(userId ?? TransactionCommandData.UserId, type);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);

        return subcategory;
    }

    private static CreateTransactionCommand GetExpense(Guid subcategoryId, Guid? paymentMethodId) =>
        GetCommand(TransactionType.Expense, subcategoryId, paymentMethodId, null);

    private static CreateTransactionCommand GetIncome(Guid subcategoryId, Guid? walletId) =>
        GetCommand(TransactionType.Income, subcategoryId, null, walletId);

    private static CreateTransactionCommand GetCommand(
        TransactionType type,
        Guid subcategoryId,
        Guid? paymentMethodId,
        Guid? walletId) => new(
            type,
            subcategoryId,
            paymentMethodId,
            walletId,
            TransactionCommandData.Description,
            TransactionCommandData.Today,
            "USD",
            25m,
            null);
}
