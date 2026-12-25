using Aurora.Coinly.Application.Transactions.Update;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Update;

public sealed class UpdateTransactionHandlerTests
{
    private readonly Category _category = CategoryCommandData.GetCategory(
        TransactionCommandData.UserId,
        "Transporte",
        TransactionType.Expense,
        "Combustible",
        "Peajes");
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateTransactionHandler _handler;

    public UpdateTransactionHandlerTests()
    {
        _userContext.UserId.Returns(TransactionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(TransactionCommandData.UtcNow);
        _dateTimeService.Today.Returns(TransactionCommandData.Today);
        _dbContext.Seed(c => c.Categories, _category);
        _dbContext.Seed(c => c.Subcategories, _category.Subcategories);
        _dbContext.Seed(c => c.PaymentMethods);
        _dbContext.Seed(c => c.Wallets);
        _handler = new UpdateTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeTheData_When_ItIsPending()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.UserId);
        Transaction transaction = SeedPendingExpense();
        _dbContext.Seed(c => c.PaymentMethods, method);
        UpdateTransactionCommand command = GetCommand(transaction) with
        {
            SubcategoryId = _category.Subcategories.Last().Id,
            PaymentMethodId = method.Id,
            Description = "Peaje",
            TransactionDate = new DateOnly(2026, 2, 25),
            Amount = 3.5m,
            Notes = "Ida y vuelta"
        };

        // Act
        Result result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.SubcategoryId.Should().Be(command.SubcategoryId);
        transaction.PaymentMethodId.Should().Be(method.Id);
        transaction.Description.Should().Be("Peaje");
        transaction.TransactionDate.Should().Be(command.TransactionDate);
        transaction.MaxPaymentDate.Should().Be(method.GetMaxPaymentDate(command.TransactionDate));
        transaction.Amount.Should().Be(new Money(3.5m, Currency.Usd));
        transaction.Notes.Should().Be("Ida y vuelta");
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ItIsPaidAndTheAmountChanges()
    {
        // Arrange
        Wallet wallet = TransactionCommandData.GetWallet(TransactionCommandData.UserId);
        Transaction transaction = TransactionCommandData.GetPaidTransaction(
            _category.Subcategories.First(),
            TransactionCommandData.Today,
            wallet);
        Seed(transaction);
        _dbContext.Seed(c => c.Wallets, wallet);

        // Act
        Result unchanged = await _handler.Handle(
            GetCommand(transaction) with { Description = "Gasolina" },
            CancellationToken.None);
        _dbContext.ClearReceivedCalls();
        Result changed = await _handler.Handle(
            GetCommand(transaction) with { Amount = 11m },
            CancellationToken.None);

        // Assert
        unchanged.IsSuccessful.Should().BeTrue();
        transaction.Description.Should().Be("Gasolina");
        await AssertNothingIsSaved(changed, TransactionErrors.PaidDataNotEditable);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItBelongsToOtherUser()
    {
        // Arrange
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId),
            TransactionCommandData.Today);
        Seed(transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction), CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(result, TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnNotFoundErrors_When_TheNewDataBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = TransactionCommandData.GetSubcategory(TransactionCommandData.OtherUserId);
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(TransactionCommandData.OtherUserId);
        Transaction transaction = SeedPendingExpense();
        _dbContext.Seed(c => c.Subcategories, [.. _category.Subcategories, subcategory]);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result withSubcategory = await _handler.Handle(
            GetCommand(transaction) with { SubcategoryId = subcategory.Id },
            CancellationToken.None);
        Result withMethod = await _handler.Handle(
            GetCommand(transaction) with { PaymentMethodId = method.Id },
            CancellationToken.None);

        // Assert
        await AssertNothingIsSaved(withSubcategory, CategoryErrors.SubcategoryNotFound);
        await AssertNothingIsSaved(withMethod, PaymentMethodErrors.NotFound);
    }

    [Fact]
    public void Should_RejectInvalidData_When_Validating()
    {
        // Arrange
        var validator = new UpdateTransactionValidator();
        UpdateTransactionCommand command = GetCommand(SeedPendingExpense());

        // Act & Assert
        validator.Validate(command).IsValid.Should().BeTrue();
        validator.Validate(command with { SubcategoryId = Guid.Empty }).IsValid.Should().BeFalse();
        validator.Validate(command with { Description = " ab " }).IsValid.Should().BeFalse();
        validator.Validate(command with { TransactionDate = default }).IsValid.Should().BeFalse();
        validator.Validate(command with { CurrencyCode = "XXX" }).IsValid.Should().BeFalse();
        validator.Validate(command with { Amount = 0m }).IsValid.Should().BeFalse();
    }

    // What a client sends when it changes nothing
    private static UpdateTransactionCommand GetCommand(Transaction transaction) => new(
        transaction.Id,
        transaction.SubcategoryId,
        transaction.PaymentMethodId,
        transaction.WalletId,
        transaction.Description,
        transaction.TransactionDate,
        transaction.Amount.Currency.Code,
        transaction.Amount.Amount,
        transaction.Notes);

    private async Task AssertNothingIsSaved(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Transaction SeedPendingExpense()
    {
        Transaction transaction = TransactionCommandData.GetPendingExpense(
            _category.Subcategories.First(),
            TransactionCommandData.Today);
        Seed(transaction);

        return transaction;
    }

    private void Seed(Transaction transaction)
    {
        _dbContext.Seed(c => c.Transactions, transaction);
        _dbContext.Seed(c => c.PaymentMethods, transaction.PaymentMethod!);
    }
}
