using Aurora.Coinly.Domain.Transactions.Events;
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

public class TransactionTests : BaseTest
{
    private static readonly DateOnly TransactionDate = TransactionData.TransactionDate;

    [Fact]
    public void Create_Should_LeaveItPending_WhenPaymentMethodIsCredit()
    {
        // Arrange
        var subcategory = GetSubcategory(TransactionType.Expense);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = TransactionData.CreateTransaction(subcategory, paymentMethod, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var transaction = result.Value;
        transaction.UserId.Should().NotBeEmpty();
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.Type.Should().Be(TransactionType.Expense);
        transaction.TransactionDate.Should().Be(TransactionDate);
        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(TransactionDate));
        transaction.MaxPaymentDate.Should().BeAfter(TransactionDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
        transaction.Notes.Should().Be(TransactionData.Notes);
        transaction.CreatedOnUtc.Should().Be(TransactionData.CreatedOnUtc);
        transaction.UpdatedOnUtc.Should().BeNull();
        AssertIsPending(transaction);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Create_Should_PayFromTheWalletOfTheMethod_WhenItIsImmediate()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);

        // Act
        var result = TransactionData.CreateTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(result.Value, wallet, TransactionDate, 90m);
        result.Value.PaymentMethodId.Should().Be(paymentMethod.Id);
        result.Value.MaxPaymentDate.Should().Be(TransactionDate);
    }

    [Fact]
    public void Create_Should_DepositInTheWallet_WhenTypeIsIncome()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = TransactionData.CreateTransaction(GetSubcategory(TransactionType.Income), null, wallet);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(result.Value, wallet, TransactionDate, 110m);
        result.Value.PaymentMethodId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_TrimDescription()
    {
        // Act
        var result = CreateIncome("  Salary  ");

        // Assert
        result.Value.Description.Should().Be("Salary");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenDescriptionIsEmpty(string description)
    {
        // Act
        var result = CreateIncome(description);

        // Assert
        AssertFails(result, TransactionErrors.DescriptionRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenDescriptionIsTooLong()
    {
        // Act
        var result = CreateIncome(new string('a', Transaction.MaxDescriptionLength + 1));

        // Assert
        AssertFails(result, TransactionErrors.DescriptionTooLong);
    }

    [Theory]
    [InlineData(TransactionType.Income, TransactionType.Expense)]
    [InlineData(TransactionType.Expense, TransactionType.Income)]
    public void Create_Should_Fail_WhenSubcategoryIsOfTheOtherType(TransactionType type, TransactionType subcategoryType)
    {
        // Act
        var result = Create(type, GetSubcategory(subcategoryType), null, TransactionData.Description);

        // Assert
        AssertFails(result, CategoryErrors.InvalidType);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetArchivedSubcategory(),
            PaymentMethodData.GetPaymentMethod(),
            null);

        // Assert
        AssertFails(result, CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            null);

        // Assert
        AssertFails(result, CategoryErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenPaymentSourceIsNotTheOneOfItsType()
    {
        // Arrange
        var expense = GetSubcategory(TransactionType.Expense);
        var income = GetSubcategory(TransactionType.Income);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var wallet = WalletData.GetWallet();

        // Act & Assert
        AssertFails(TransactionData.CreateTransaction(expense, null, null), TransactionErrors.PaymentMethodRequired);
        AssertFails(TransactionData.CreateTransaction(expense, paymentMethod, wallet), TransactionErrors.WalletNotAllowed);
        AssertFails(TransactionData.CreateTransaction(income, null, null), TransactionErrors.WalletRequired);
        AssertFails(TransactionData.CreateTransaction(income, paymentMethod, wallet), TransactionErrors.PaymentMethodNotAllowed);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    [Fact]
    public void Create_Should_Fail_WhenPaymentMethodIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Expense),
            GetArchivedMethod(),
            null);

        // Assert
        AssertFails(result, PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenWalletIsArchived()
    {
        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Income),
            null,
            WalletData.GetArchivedWallet());

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateMethodHasNoFunds()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();

        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(TransactionType.Expense),
            PaymentMethodData.GetImmediatePaymentMethod(wallet),
            null);

        // Assert
        AssertFails(result, WalletErrors.InsufficientFunds);
        wallet.Balance.IsZero().Should().BeTrue();
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Create_Should_Fail_WhenWalletHasOtherCurrency(TransactionType type)
    {
        // Arrange
        var wallet = WalletData.GetWallet(new Money(100m, Currency.Eur), false);
        var isIncome = type is TransactionType.Income;

        // Act
        var result = TransactionData.CreateTransaction(
            GetSubcategory(type),
            isIncome ? null : PaymentMethodData.GetImmediatePaymentMethod(wallet),
            isIncome ? wallet : null);

        // Assert
        AssertFails(result, WalletErrors.CurrenciesNotMatch);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void Pay_Should_TakeTheMoneyFromTheWallet_WhenExpenseIsPending()
    {
        // Arrange
        var transaction = GetPendingExpense();
        var wallet = WalletData.GetWallet();
        var paymentDate = TransactionDate.AddDays(3);

        // Act
        var result = transaction.Pay(wallet, paymentDate, TransactionData.CreatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPaid(transaction, wallet, paymentDate, 90m);
    }

    [Fact]
    public void Pay_Should_Fail_WhenItIsAlreadyPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);

        // Act
        var result = transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.NotPending);
        wallet.Balance.Amount.Should().Be(90m);
    }

    [Fact]
    public void Pay_Should_Succeed_WhenPaymentMethodWasArchivedLater()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = GetPendingExpense(paymentMethod);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
    }

    [Fact]
    public void Pay_Should_LeaveNegativeBalance_WhenWalletAllowsNegative()
    {
        // Arrange
        var wallet = WalletData.GetWallet(new Money(5m, Currency.Usd), true);

        // Act
        var result = GetPendingExpense().Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(-5m, Currency.Usd));
    }

    [Fact]
    public void Pay_Should_ChangeNothing_WhenWalletDoesNotAcceptIt()
    {
        AssertPaymentFails(WalletData.GetWallet(new Money(5m, Currency.Usd), false), WalletErrors.InsufficientFunds);
        AssertPaymentFails(WalletData.GetWallet(new Money(100m, Currency.Eur), false), WalletErrors.CurrenciesNotMatch);
        AssertPaymentFails(WalletData.GetSavingsWallet(), WalletErrors.SavingsCannotPay);
        AssertPaymentFails(WalletData.GetArchivedWallet(), WalletErrors.IsArchived);
    }

    [Fact]
    public void Pay_Should_ChangeNothing_WhenPaymentDateIsBeforeTransactionDate()
    {
        // Arrange
        var transaction = GetPendingExpense();
        var wallet = WalletData.GetWallet();

        // Act
        var result = transaction.Pay(wallet, TransactionDate.AddDays(-1), TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.InvalidPaymentDate(TransactionDate));
        AssertIsPending(transaction);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    private static void AssertPaymentFails(Wallet wallet, BaseError error)
    {
        var transaction = GetPendingExpense();
        var balance = wallet.Balance;
        var operations = wallet.Operations.Count;

        AssertFails(transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc), error);

        AssertIsPending(transaction);
        transaction.DomainEvents.Should().BeEmpty();
        wallet.Balance.Should().Be(balance);
        wallet.Operations.Should().HaveCount(operations);
    }

    private static void AssertIsPending(Transaction transaction)
    {
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.PaymentDate.Should().BeNull();
        transaction.PaidOnUtc.Should().BeNull();
        transaction.WalletId.Should().BeNull();
    }

    private static void AssertIsPaid(
        Transaction transaction,
        Wallet wallet,
        DateOnly paymentDate,
        decimal expectedBalance,
        DateTime? paidOnUtc = null)
    {
        transaction.Status.Should().Be(TransactionStatus.Paid);
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentDate.Should().Be(paymentDate);
        transaction.PaidOnUtc.Should().Be(paidOnUtc ?? TransactionData.CreatedOnUtc);
        transaction.WalletId.Should().Be(wallet.Id);
        wallet.Balance.Amount.Should().Be(expectedBalance);
        wallet.Operations.Should().ContainSingle(x => x.TransactionId == transaction.Id && x.Date == paymentDate);
        AssertDomainEventWasPublished<TransactionPaidEvent>(transaction).TransactionId.Should().Be(transaction.Id);
    }

    private static void AssertFails(Result<Transaction> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }

    private static Result<Transaction> CreateIncome(string description) =>
        Create(TransactionType.Income, GetSubcategory(TransactionType.Income), WalletData.GetWallet(), description);

    private static Result<Transaction> Create(
        TransactionType type,
        Subcategory subcategory,
        Wallet? wallet,
        string description) => Transaction.Create(
            UserData.GetUser().Id,
            type,
            description,
            subcategory,
            TransactionDate,
            TransactionData.Amount,
            null,
            wallet,
            TransactionData.Notes,
            TransactionData.CreatedOnUtc);

    private static Transaction GetPendingExpense() => GetPendingExpense(PaymentMethodData.GetPaymentMethod());

    private static Transaction GetPendingExpense(PaymentMethod paymentMethod) =>
        TransactionData.GetTransaction(CategoryData.GetCategory(), paymentMethod);

    private static Subcategory GetSubcategory(TransactionType type) => CategoryData.GetCategory(type).Subcategories.First();

    private static Subcategory GetArchivedSubcategory()
    {
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        return subcategory;
    }

    private static PaymentMethod GetArchivedMethod()
    {
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        return paymentMethod;
    }
}
