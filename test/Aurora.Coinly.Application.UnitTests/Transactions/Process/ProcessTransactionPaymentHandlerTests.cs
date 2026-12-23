using Aurora.Coinly.Application.Transactions.Process;
using Aurora.Coinly.Application.UnitTests.Categories;
using Aurora.Coinly.Application.UnitTests.Methods;

namespace Aurora.Coinly.Application.UnitTests.Transactions.Process;

public sealed class ProcessTransactionPaymentHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ProcessTransactionPaymentHandler _handler;

    public ProcessTransactionPaymentHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ProcessTransactionPaymentHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_PayCreditExpense_When_WalletIsOwn()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        wallet.AvailableAmount.Should().Be(new Money(75m, Currency.Usd));
    }

    [Fact]
    public async Task Should_SaveNothing_When_WalletHasOtherCurrency()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId, 100m, "EUR");
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.CurrenciesNotMatch);
        transaction.IsPaid.Should().BeFalse();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TransactionBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnWalletNotFoundError_When_WalletBelongsToOtherUser()
    {
        // Arrange
        Wallet wallet = PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.OtherUserId);
        Transaction transaction = GetCreditExpense(PaymentMethodCommandData.UserId);
        _dbContext.Seed(c => c.Wallets, wallet);
        _dbContext.Seed(c => c.Transactions, transaction);

        // Act
        Result result = await _handler.Handle(GetCommand(transaction, wallet), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NotFound);
        transaction.IsPaid.Should().BeFalse();
    }

    private static ProcessTransactionPaymentCommand GetCommand(Transaction transaction, Wallet wallet) =>
        new([transaction.Id], wallet.Id, PaymentMethodCommandData.Today);

    private static Transaction GetCreditExpense(Guid userId) => Transaction.Create(
        userId,
        "Gasolina",
        CategoryCommandData.GetCategory(userId, "Transporte", TransactionType.Expense, "Combustible").Subcategories.First(),
        PaymentMethodCommandData.Today,
        new DateOnly(2026, 4, 5),
        new Money(25m, Currency.Usd),
        PaymentMethodCommandData.GetCreditMethod(userId),
        null,
        PaymentMethodCommandData.UtcNow).Value;
}
