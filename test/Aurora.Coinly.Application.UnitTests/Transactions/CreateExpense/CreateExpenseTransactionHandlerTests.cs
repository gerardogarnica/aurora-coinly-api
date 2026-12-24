using Aurora.Coinly.Application.Transactions.CreateExpense;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense;

public sealed class CreateExpenseTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateExpenseTransactionHandler _handler;

    public CreateExpenseTransactionHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(CategoryCommandData.Today);
        _handler = new CreateExpenseTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryRequiredError_When_IdBelongsToCategory()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryRequired);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_IdBelongsToCategoryOfOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnInvalidTypeError_When_SubcategoryIsIncome()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.InvalidType);
    }

    [Fact]
    public async Task Should_PayFromMethodWallet_When_MethodIsImmediate()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Guid subcategoryId = SeedExpenseSubcategory();
        _dbContext.Seed(c => c.PaymentMethods, method);
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.IsPaid &&
            x.WalletId == wallet.Id &&
            x.PaymentDate == CategoryCommandData.Today &&
            x.MaxPaymentDate == CategoryCommandData.Today));
        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
        wallet.Operations.Should().Contain(x => x.Type == WalletHistoryType.Withdrawal);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_LeaveExpensePending_When_MethodIsCredit()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        Guid subcategoryId = SeedExpenseSubcategory();
        _dbContext.Seed(c => c.PaymentMethods, method);
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transactions.Received(1).Add(Arg.Is<Transaction>(x =>
            x.Status == TransactionStatus.Pending &&
            x.WalletId == null &&
            x.MaxPaymentDate == new DateOnly(2026, 4, 5)));
    }

    [Theory]
    [InlineData(10, "USD")]
    [InlineData(100, "EUR")]
    public async Task Should_SaveNothing_When_ImmediatePaymentFails(int availableAmount, string walletCurrency)
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, availableAmount, walletCurrency);
        PaymentMethod method = PaymentMethodCommandData.GetImmediateMethod(wallet);
        Guid subcategoryId = SeedExpenseSubcategory();
        _dbContext.Seed(c => c.PaymentMethods, method);
        DbSet<Transaction> transactions = _dbContext.Seed(c => c.Transactions);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(walletCurrency == "USD" ? WalletErrors.InsufficientFunds : WalletErrors.CurrenciesNotMatch);
        transactions.DidNotReceive().Add(Arg.Any<Transaction>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnPaymentMethodNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        Guid subcategoryId = SeedExpenseSubcategory();
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(subcategoryId, method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
    }

    private static CreateExpenseTransactionCommand GetCommand(Guid subcategoryId, Guid? paymentMethodId = null) => new(
        subcategoryId,
        paymentMethodId ?? Guid.NewGuid(),
        "Gasolina",
        CategoryCommandData.Today,
        "USD",
        25m,
        null);

    private Guid SeedExpenseSubcategory()
    {
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        return category.Subcategories.First().Id;
    }

    private void SeedCategories(params Category[] categories)
    {
        _dbContext.Seed(c => c.Categories, categories);
        _dbContext.Seed(c => c.Subcategories, categories.SelectMany(x => x.Subcategories));
    }
}
