using Aurora.Coinly.Domain.Transactions.Events;
using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

public class TransactionTests : BaseTest
{
    private static readonly DateOnly TransactionDate = new(2026, 3, 10);

    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var transactionDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        // Assert
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.SubcategoryId.Should().Be(category.Subcategories.First().Id);
        transaction.Type.Should().Be(TransactionType.Expense);
        transaction.TransactionDate.Should().Be(transactionDate);
        transaction.MaxPaymentDate.Should().Be(transactionDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
        transaction.Notes.Should().Be(TransactionData.Notes);
        transaction.Status.Should().Be(TransactionStatus.Pending);
    }

    [Fact]
    public void Pay_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);
        var paymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var wallet = WalletData.GetWallet();

        // Act
        var result = transaction.Pay(
            wallet,
            paymentDate,
            DateTime.UtcNow);

        transaction = result.Value;

        // Assert
        transaction.Status.Should().Be(TransactionStatus.Paid);
        transaction.PaymentDate.Should().Be(paymentDate);
        transaction.WalletId.Should().NotBeNull();
        transaction.WalletId.Should().Be(wallet.Id);
        transaction.PaidOnUtc.Should().NotBeNull();
    }

    [Fact]
    public void Pay_Should_RaiseTransactionPaidEvent()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);
        var paymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var wallet = WalletData.GetWallet();

        // Act
        var result = transaction.Pay(
            wallet,
            paymentDate,
            DateTime.UtcNow);

        transaction = result.Value;

        // Assert
        var domainEvent = AssertDomainEventWasPublished<TransactionPaidEvent>(transaction);
        domainEvent.Should().NotBeNull();
        domainEvent.TransactionId.Should().Be(transaction.Id);
    }

    [Fact]
    public void Pay_Should_Fail_WhenTransactionIsNotPending()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);
        var paymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var wallet = WalletData.GetWallet();

        // Act
        transaction.Remove(DateTime.UtcNow);

        var result = transaction.Pay(
            wallet,
            paymentDate,
            DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPending);
    }

    [Fact]
    public void Remove_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        // Act
        var result = transaction.Remove(DateTime.UtcNow);
        transaction = result.Value;

        // Assert
        transaction.Status.Should().Be(TransactionStatus.Removed);
        transaction.RemovedOnUtc.Should().NotBeNull();
    }

    [Fact]
    public void Remove_Should_Fail_WhenTransactionIsPaid()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        // Act
        transaction.Pay(
            WalletData.GetWallet(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateTime.UtcNow);

        var result = transaction.Remove(DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.AlreadyPaid);
    }

    [Fact]
    public void Remove_Should_Fail_WhenTransactionIsRemoved()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        // Act
        transaction.Remove(DateTime.UtcNow);
        var result = transaction.Remove(DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.AlreadyRemoved);
    }

    [Fact]
    public void UndoPayment_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        transaction.Pay(
            WalletData.GetWallet(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateTime.UtcNow);

        // Act
        var result = transaction.UndoPayment(DateTime.UtcNow);
        transaction = result.Value;

        // Assert
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.PaymentDate.Should().BeNull();
        transaction.WalletId.Should().BeNull();
        transaction.PaidOnUtc.Should().BeNull();
    }

    [Fact]
    public void UndoPayment_Should_RaiseTransactionPaymentUndoneEvent()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        transaction.Pay(
            WalletData.GetWallet(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            DateTime.UtcNow);

        // Act
        var result = transaction.UndoPayment(DateTime.UtcNow);
        transaction = result.Value;

        // Assert
        var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
        domainEvent.Should().NotBeNull();
        domainEvent.TransactionId.Should().Be(transaction.Id);
    }

    [Fact]
    public void UndoPayment_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);

        // Act
        var result = transaction.UndoPayment(DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
    }

    [Fact]
    public void Remove_Should_SetProperties_WhenTransactionDateIsOld()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var transaction = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            new DateOnly(2020, 1, 1)).Value;

        // Act
        var result = transaction.Remove(DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Removed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, DateTime.UtcNow);

        // Act
        var result = TransactionData.CreateTransaction(
            subcategory,
            PaymentMethodData.GetPaymentMethod(),
            DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(DateTime.UtcNow);

        // Act
        var result = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenPaymentMethodIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            paymentMethod,
            TransactionDate);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Pay_Should_Succeed_WhenPaymentMethodWasArchivedLater()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = GetExpense(paymentMethod);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.IsPaid.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
    }

    [Fact]
    public void Pay_Should_Fail_WhenWalletHasOtherCurrency()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        var wallet = WalletData.GetWallet(new Money(100.0m, Currency.Eur), false);

        // Act
        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.CurrenciesNotMatch);
        transaction.Status.Should().Be(TransactionStatus.Pending);
    }

    [Fact]
    public void Pay_Should_Fail_WhenWalletHasInsufficientFunds()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        var wallet = WalletData.GetWallet(new Money(5.0m, Currency.Usd), false);

        // Act
        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.InsufficientFunds);
        wallet.Balance.Should().Be(new Money(5.0m, Currency.Usd));
    }

    [Fact]
    public void Pay_Should_LeaveNegativeBalance_WhenWalletAllowsNegative()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        var wallet = WalletData.GetWallet(new Money(5.0m, Currency.Usd), true);

        // Act
        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(-5.0m, Currency.Usd));
    }

    [Fact]
    public void Pay_Should_Fail_WhenExpenseIsPaidFromSavingsWallet()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.WalletId.Should().BeNull();
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Pay_Should_Fail_WhenWalletIsArchived(TransactionType type)
    {
        // Arrange
        var transaction = TransactionData.CreateTransaction(
            CategoryData.GetCategory(type).Subcategories.First(),
            null,
            TransactionDate).Value;
        var wallet = WalletData.GetArchivedWallet();

        // Act
        var result = transaction.Pay(wallet, TransactionDate, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        transaction.Status.Should().Be(TransactionStatus.Pending);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void Pay_Should_ChangeNothing_WhenPaymentDateIsBeforeTransactionDate()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        var wallet = WalletData.GetWallet();

        // Act
        var result = transaction.Pay(wallet, TransactionDate.AddDays(-1), PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        transaction.Status.Should().Be(TransactionStatus.Pending);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    [Fact]
    public void UndoPayment_Should_Fail_WhenPaymentMethodIsImmediate()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = GetExpense(PaymentMethodData.GetImmediatePaymentMethod(wallet));
        transaction.Pay(wallet, TransactionDate, PaymentMethodData.CreatedOnUtc);

        // Act
        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.ImmediatePaymentNotReversible);
        transaction.IsPaid.Should().BeTrue();
        transaction.WalletId.Should().Be(wallet.Id);
    }

    [Fact]
    public void UndoPayment_Should_Succeed_WhenCreditPaymentIsOld()
    {
        // Arrange
        var transaction = GetExpense(PaymentMethodData.GetPaymentMethod());
        transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.CreatedOnUtc);

        // Act
        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc.AddYears(1));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Pending);
    }

    [Fact]
    public void UndoPayment_Should_Succeed_WhenTransactionHasNoPaymentMethod()
    {
        // Arrange
        var transaction = TransactionData.CreateTransaction(
            CategoryData.GetCategory().Subcategories.First(),
            null,
            TransactionDate).Value;
        transaction.Pay(WalletData.GetWallet(), TransactionDate, PaymentMethodData.CreatedOnUtc);

        // Act
        var result = transaction.UndoPayment(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Pending);
    }

    private static Transaction GetExpense(PaymentMethod paymentMethod) =>
        TransactionData.CreateTransaction(
            CategoryData.GetCategory().Subcategories.First(),
            paymentMethod,
            TransactionDate).Value;
}
