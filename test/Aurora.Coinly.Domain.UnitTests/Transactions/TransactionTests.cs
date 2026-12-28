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
    private static readonly DateOnly RevertedOn = new(2026, 3, 15);
    private static readonly DateOnly Today = new(2026, 3, 15);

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

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Void_Should_PutTheMoneyBack_WhenItIsPaid(TransactionType type)
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(type, wallet);

        // Act
        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Voided);
        transaction.VoidedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
        transaction.PaymentDate.Should().Be(TransactionDate);
        transaction.WalletId.Should().Be(wallet.Id);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Date == RevertedOn);
        AssertUnpaidEvent(transaction);
    }

    [Fact]
    public void Void_Should_MoveNoMoney_WhenItIsPending()
    {
        // Arrange
        var transaction = GetPendingExpense();

        // Act
        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Voided);
        transaction.VoidedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Void_Should_BeFinal()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
        transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Act & Assert
        AssertFails(transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.IsVoided);
        AssertFails(transaction.Pay(wallet, TransactionDate, TransactionData.UpdatedOnUtc), TransactionErrors.NotPending);
        AssertFails(transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.NotPaid);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
    }

    [Fact]
    public void Void_Should_ChangeNothing_WhenTheIncomeWasAlreadySpent()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
        wallet.AdjustBalance(new Money(5m, Currency.Usd), null, RevertedOn, TransactionData.UpdatedOnUtc);
        transaction.ClearDomainEvents();

        // Act
        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, WalletErrors.InsufficientFunds);
        transaction.IsPaid.Should().BeTrue();
        transaction.VoidedOnUtc.Should().BeNull();
        transaction.DomainEvents.Should().BeEmpty();
        wallet.Balance.Amount.Should().Be(5m);
    }

    [Fact]
    public void Void_Should_ChangeNothing_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
        wallet.Archive(WalletData.UpdatedOnUtc);

        // Act
        var result = transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
        transaction.IsPaid.Should().BeTrue();
    }

    [Fact]
    public void UndoPayment_Should_LeaveItPendingAndPutTheMoneyBack()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = GetPendingExpense();
        var maxPaymentDate = transaction.MaxPaymentDate;
        transaction.Pay(wallet, TransactionDate, TransactionData.CreatedOnUtc);

        // Act
        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPending(transaction);
        transaction.MaxPaymentDate.Should().Be(maxPaymentDate);
        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.PaymentUndone && x.Date == RevertedOn);
        AssertUnpaidEvent(transaction);
    }

    [Fact]
    public void UndoPayment_Should_LetItBePaidAgainFromOtherWallet()
    {
        // Arrange
        var wrongWallet = WalletData.GetWallet();
        var rightWallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wrongWallet);
        transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Act
        var result = transaction.Pay(rightWallet, RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.WalletId.Should().Be(rightWallet.Id);
        transaction.PaymentDate.Should().Be(RevertedOn);
        wrongWallet.Balance.Should().Be(WalletData.InitialBalance);
        rightWallet.Balance.Amount.Should().Be(90m);
    }

    [Fact]
    public void UndoPayment_Should_Succeed_WhenPaymentMethodWasArchivedLater()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = GetPendingExpense(paymentMethod);
        transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.CreatedOnUtc);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void UndoPayment_Should_Fail_WhenItIsNotPaid()
    {
        // Act
        var result = GetPendingExpense().UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.NotPaid);
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void UndoPayment_Should_Fail_WhenItWasNotACreditExpense(TransactionType type)
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var isIncome = type is TransactionType.Income;
        var transaction = TransactionData.CreateTransaction(
            GetSubcategory(type),
            isIncome ? null : PaymentMethodData.GetImmediatePaymentMethod(wallet),
            isIncome ? wallet : null).Value;
        var balance = wallet.Balance;

        // Act
        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.PaymentNotReversible);
        transaction.IsPaid.Should().BeTrue();
        wallet.Balance.Should().Be(balance);
    }

    [Fact]
    public void UndoPayment_Should_ChangeNothing_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
        wallet.Archive(WalletData.UpdatedOnUtc);

        // Act
        var result = transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, WalletErrors.IsArchived);
        transaction.IsPaid.Should().BeTrue();
        transaction.WalletId.Should().Be(wallet.Id);
    }

    [Fact]
    public void Plan_Should_MoveNoMoney()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var subcategory = GetSubcategory(TransactionType.Income);

        // Act
        var result = TransactionData.PlanTransaction(subcategory, null, wallet);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var transaction = result.Value;
        transaction.Status.Should().Be(TransactionStatus.Planned);
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.TransactionDate.Should().Be(TransactionData.ExpectedDate);
        transaction.MaxPaymentDate.Should().Be(TransactionData.ExpectedDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.WalletId.Should().Be(wallet.Id);
        transaction.PaymentDate.Should().BeNull();
        transaction.PaidOnUtc.Should().BeNull();
        transaction.DomainEvents.Should().BeEmpty();
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Plan_Should_Succeed_WhenThereIsNoMethodOrWalletYet(TransactionType type)
    {
        // Act
        var result = TransactionData.PlanTransaction(GetSubcategory(type), null, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.PaymentMethodId.Should().BeNull();
        result.Value.WalletId.Should().BeNull();
    }

    [Fact]
    public void Plan_Should_NotCheckTheBalance()
    {
        // Act
        var result = TransactionData.PlanTransaction(
            GetSubcategory(TransactionType.Expense),
            PaymentMethodData.GetImmediatePaymentMethod(WalletData.GetEmptyWallet()),
            null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Plan_Should_Fail_WhenDataIsNotValid()
    {
        // Arrange
        var expense = GetSubcategory(TransactionType.Expense);
        var income = GetSubcategory(TransactionType.Income);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var wallet = WalletData.GetWallet();

        // Act & Assert
        AssertFails(TransactionData.PlanTransaction(GetArchivedSubcategory(), null, null), CategoryErrors.SubcategoryIsArchived);
        AssertFails(TransactionData.PlanTransaction(expense, null, wallet), TransactionErrors.WalletNotAllowed);
        AssertFails(TransactionData.PlanTransaction(income, paymentMethod, null), TransactionErrors.PaymentMethodNotAllowed);
        AssertFails(TransactionData.PlanTransaction(expense, GetArchivedMethod(), null), PaymentMethodErrors.IsArchived);
        AssertFails(TransactionData.PlanTransaction(income, null, WalletData.GetArchivedWallet()), WalletErrors.IsArchived);
    }

    [Fact]
    public void Confirm_Should_DepositTheRealAmount_WhenItIsAnIncome()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Income), null, wallet).Value;

        // Act
        var result = transaction.Confirm(TransactionDate, 25m, null, null, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.TransactionDate.Should().Be(TransactionDate);
        transaction.Amount.Should().Be(new Money(25m, Currency.Usd));
        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
        AssertIsPaid(transaction, wallet, TransactionDate, 125m, TransactionData.UpdatedOnUtc);
    }

    [Fact]
    public void Confirm_Should_LeaveItPending_WhenPaymentMethodIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null).Value;

        // Act
        var result = transaction.Confirm(TransactionDate, 10m, null, null, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AssertIsPending(transaction);
        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(TransactionDate));
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Confirm_Should_UseTheOtherMethod_WhenItIsGiven()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        var transaction = TransactionData.PlanTransaction(
            GetSubcategory(TransactionType.Expense),
            PaymentMethodData.GetPaymentMethod(),
            null).Value;

        // Act
        var result = transaction.Confirm(TransactionDate, 10m, paymentMethod, null, TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
        AssertIsPaid(transaction, wallet, TransactionDate, 90m, TransactionData.UpdatedOnUtc);
    }

    [Fact]
    public void Confirm_Should_LeaveItPlanned_WhenThereIsNoMethodOrWallet()
    {
        AssertConfirmationFails(GetSubcategory(TransactionType.Expense), null, null, TransactionErrors.PaymentMethodRequired);
        AssertConfirmationFails(GetSubcategory(TransactionType.Income), null, null, TransactionErrors.WalletRequired);
    }

    [Fact]
    public void Confirm_Should_LeaveItPlanned_WhenWalletDoesNotAcceptIt()
    {
        // Arrange
        var expense = GetSubcategory(TransactionType.Expense);
        var empty = WalletData.GetEmptyWallet();
        var euros = WalletData.GetWallet(new Money(100m, Currency.Eur), false);

        // Act & Assert
        AssertConfirmationFails(expense, PaymentMethodData.GetImmediatePaymentMethod(empty), null, WalletErrors.InsufficientFunds);
        AssertConfirmationFails(GetSubcategory(TransactionType.Income), null, euros, WalletErrors.CurrenciesNotMatch);
    }

    [Fact]
    public void Confirm_Should_LeaveItPlanned_WhenSomethingWasArchivedLater()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var withArchivedSubcategory = TransactionData.PlanTransaction(category.Subcategories.First(), paymentMethod, null).Value;
        var withArchivedMethod = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), paymentMethod, null).Value;

        // Act
        category.ArchiveSubcategory(withArchivedSubcategory.SubcategoryId, CategoryData.UpdatedOnUtc);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Assert
        AssertConfirmationFails(withArchivedSubcategory, CategoryErrors.SubcategoryIsArchived);
        AssertConfirmationFails(withArchivedMethod, PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Planned_Should_NotBePaidVoidedOrUndone()
    {
        // Arrange
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;

        // Act & Assert
        AssertFails(
            transaction.Pay(WalletData.GetWallet(), TransactionDate, TransactionData.UpdatedOnUtc),
            TransactionErrors.NotPending);
        AssertFails(transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.IsPlanned);
        AssertFails(transaction.UndoPayment(RevertedOn, TransactionData.UpdatedOnUtc), TransactionErrors.NotPaid);
        transaction.Discard().IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Planned);
    }

    [Fact]
    public void ConfirmAndDiscard_Should_Fail_WhenItIsNotPlanned()
    {
        // Arrange
        var pending = GetPendingExpense();
        var paid = TransactionData.GetPaidTransaction(TransactionType.Income, WalletData.GetWallet());
        var voided = GetPendingExpense();
        voided.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Act & Assert
        foreach (var transaction in new[] { pending, paid, voided })
        {
            AssertFails(
                transaction.Confirm(TransactionDate, 10m, null, null, TransactionData.UpdatedOnUtc),
                TransactionErrors.NotPlanned);
            transaction.Discard().Error.Should().Be(TransactionErrors.NotPlanned);
        }
    }

    [Fact]
    public void Update_Should_ChangeEverything_WhenItIsPending()
    {
        // Arrange
        var transaction = GetPendingExpense();
        var subcategory = GetSubcategory(TransactionType.Expense);
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var newDate = new DateOnly(2026, 2, 25);
        var newAmount = new Money(35m, Currency.Eur);

        // Act
        var result = transaction.Update(
            "  Other description  ",
            subcategory,
            newDate,
            newAmount,
            paymentMethod,
            null,
            "Other notes",
            Today,
            TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Description.Should().Be("Other description");
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.TransactionDate.Should().Be(newDate);
        transaction.Amount.Should().Be(newAmount);
        transaction.PaymentMethodId.Should().Be(paymentMethod.Id);
        transaction.MaxPaymentDate.Should().Be(paymentMethod.GetMaxPaymentDate(newDate));
        transaction.Notes.Should().Be("Other notes");
        transaction.UpdatedOnUtc.Should().Be(TransactionData.UpdatedOnUtc);
        AssertIsPending(transaction);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Update_Should_KeepMaxPaymentDate_WhenDateAndMethodAreTheSame()
    {
        // Arrange: the billing cycle of the method changes after the expense was created
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = GetPendingExpense(paymentMethod);
        var maxPaymentDate = transaction.MaxPaymentDate;
        paymentMethod.Update(
            PaymentMethodData.Name,
            null,
            BillingCycle.Create(1, 28).Value,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = Update(transaction, amount: new Money(12m, Currency.Usd));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Amount.Amount.Should().Be(12m);
        transaction.MaxPaymentDate.Should().Be(maxPaymentDate);
        transaction.MaxPaymentDate.Should().NotBe(paymentMethod.GetMaxPaymentDate(TransactionDate));
    }

    [Fact]
    public void Update_Should_ChangeNothing_WhenPendingDataIsNotValid()
    {
        // Arrange
        var immediate = PaymentMethodData.GetImmediatePaymentMethod();
        var income = GetSubcategory(TransactionType.Income);

        // Act & Assert
        AssertPendingUpdateFails(x => Update(x, date: Today.AddDays(1)), TransactionErrors.DateInFuture);
        AssertPendingUpdateFails(x => Update(x, paymentMethod: immediate), TransactionErrors.CreditMethodRequired);
        AssertPendingUpdateFails(x => Update(x, paymentMethod: GetArchivedMethod()), PaymentMethodErrors.IsArchived);
        AssertPendingUpdateFails(x => Update(x, wallet: WalletData.GetWallet()), TransactionErrors.WalletNotAllowed);
        AssertPendingUpdateFails(x => Update(x, subcategory: income), CategoryErrors.InvalidType);
        AssertPendingUpdateFails(x => Update(x, subcategory: GetArchivedSubcategory()), CategoryErrors.SubcategoryIsArchived);
        AssertPendingUpdateFails(x => Update(x, description: " "), TransactionErrors.DescriptionRequired);
    }

    [Fact]
    public void Update_Should_KeepWhatWasArchivedLater()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        var transaction = TransactionData.GetTransaction(category, paymentMethod);
        category.Archive(CategoryData.UpdatedOnUtc);
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = Update(transaction, description: "Other description");

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Description.Should().Be("Other description");
    }

    [Theory]
    [InlineData(TransactionType.Income)]
    [InlineData(TransactionType.Expense)]
    public void Update_Should_ChangeWhatMovesNoMoney_WhenItIsPaid(TransactionType type)
    {
        // Arrange
        var category = CategoryData.GetCategory(type);
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(category.Subcategories.First(), wallet);
        var balance = wallet.Balance;
        var subcategory = category.Subcategories.Last();
        transaction.ClearDomainEvents();

        // Act
        var result = Update(transaction, description: "Other description", subcategory: subcategory);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Description.Should().Be("Other description");
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.IsPaid.Should().BeTrue();
        transaction.WalletId.Should().Be(wallet.Id);
        transaction.PaymentDate.Should().Be(TransactionDate);
        wallet.Balance.Should().Be(balance);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Update_Should_RaiseNoEvent_WhenPaidOneChangesCategory()
    {
        // Arrange
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
        var subcategory = GetSubcategory(TransactionType.Expense);
        transaction.ClearDomainEvents();

        // Act
        var result = Update(transaction, subcategory: subcategory);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Update_Should_Fail_WhenPaidOneChangesWhatMovedTheMoney()
    {
        // Arrange
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, WalletData.GetWallet());
        var otherMethod = PaymentMethodData.GetPaymentMethod();

        // Act & Assert
        AssertFails(Update(transaction, date: TransactionDate.AddDays(-1)), TransactionErrors.PaidDataNotEditable);
        AssertFails(Update(transaction, amount: new Money(11m, Currency.Usd)), TransactionErrors.PaidDataNotEditable);
        AssertFails(Update(transaction, amount: new Money(10m, Currency.Eur)), TransactionErrors.PaidDataNotEditable);
        AssertFails(Update(transaction, paymentMethod: otherMethod), TransactionErrors.PaidDataNotEditable);
        AssertFails(Update(transaction, wallet: WalletData.GetWallet()), TransactionErrors.PaidDataNotEditable);
        transaction.TransactionDate.Should().Be(TransactionDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.UpdatedOnUtc.Should().BeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenPaidExpenseIsSentWithoutItsWallet()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);

        // Act: everything else is what it had
        var result = transaction.Update(
            "Other description",
            transaction.Subcategory,
            transaction.TransactionDate,
            transaction.Amount,
            transaction.PaymentMethod,
            null,
            transaction.Notes,
            Today,
            TransactionData.UpdatedOnUtc);

        // Assert
        AssertFails(result, TransactionErrors.PaidDataNotEditable);
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.WalletId.Should().Be(wallet.Id);
    }

    [Fact]
    public void Update_Should_ChangeEverything_WhenItIsPlanned()
    {
        // Arrange
        var transaction = TransactionData.PlanTransaction(
            GetSubcategory(TransactionType.Expense),
            PaymentMethodData.GetPaymentMethod(),
            null).Value;
        var newDate = TransactionData.ExpectedDate.AddMonths(1);

        // Act
        var result = transaction.Update(
            "Other description",
            GetSubcategory(TransactionType.Expense),
            newDate,
            new Money(35m, Currency.Eur),
            null,
            null,
            null,
            Today,
            TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Planned);
        transaction.TransactionDate.Should().Be(newDate);
        transaction.MaxPaymentDate.Should().Be(newDate);
        transaction.Amount.Should().Be(new Money(35m, Currency.Eur));
        transaction.PaymentMethodId.Should().BeNull();
        transaction.Notes.Should().BeNull();
        transaction.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    public void Update_Should_CheckTheNewExpectedDate_WhenItIsPlanned(int daysFromToday, bool isAccepted)
    {
        // Arrange
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;

        // Act
        var result = Update(transaction, date: Today.AddDays(daysFromToday));

        // Assert
        result.IsSuccessful.Should().Be(isAccepted);
        result.Error.Should().Be(isAccepted ? BaseError.None : TransactionErrors.ExpectedDateInPast);
    }

    [Fact]
    public void Update_Should_KeepAnExpectedDateThatAlreadyPassed()
    {
        // Arrange
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Expense), null, null).Value;

        // Act
        var result = transaction.Update(
            "Other description",
            transaction.Subcategory,
            transaction.TransactionDate,
            transaction.Amount,
            null,
            null,
            null,
            TransactionData.ExpectedDate.AddDays(10),
            TransactionData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Update_Should_OnlyRejectAnArchivedWallet_WhenItIsNew()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var transaction = TransactionData.PlanTransaction(GetSubcategory(TransactionType.Income), null, wallet).Value;
        wallet.Archive(WalletData.UpdatedOnUtc);

        // Act & Assert
        Update(transaction, description: "Other description").IsSuccessful.Should().BeTrue();
        AssertFails(Update(transaction, wallet: WalletData.GetArchivedWallet()), WalletErrors.IsArchived);
    }

    [Fact]
    public void Update_Should_Fail_WhenItIsVoided()
    {
        // Arrange
        var transaction = GetPendingExpense();
        transaction.Void(RevertedOn, TransactionData.UpdatedOnUtc);

        // Act & Assert
        AssertFails(Update(transaction, description: "Other description"), TransactionErrors.IsVoided);
        transaction.Description.Should().Be(TransactionData.Description);
    }

    // Changes only what is given, like a client that sends the rest back untouched
    private static Result<Transaction> Update(
        Transaction transaction,
        string? description = null,
        Subcategory? subcategory = null,
        DateOnly? date = null,
        Money? amount = null,
        PaymentMethod? paymentMethod = null,
        Wallet? wallet = null) => transaction.Update(
            description ?? transaction.Description,
            subcategory ?? transaction.Subcategory,
            date ?? transaction.TransactionDate,
            amount ?? transaction.Amount,
            paymentMethod ?? transaction.PaymentMethod,
            wallet ?? transaction.Wallet,
            transaction.Notes,
            Today,
            TransactionData.UpdatedOnUtc);

    private static void AssertPendingUpdateFails(Func<Transaction, Result<Transaction>> update, BaseError error)
    {
        var transaction = GetPendingExpense();
        var subcategoryId = transaction.SubcategoryId;

        AssertFails(update(transaction), error);

        AssertIsPending(transaction);
        transaction.Description.Should().Be(TransactionData.Description);
        transaction.SubcategoryId.Should().Be(subcategoryId);
        transaction.TransactionDate.Should().Be(TransactionDate);
        transaction.UpdatedOnUtc.Should().BeNull();
    }

    private static void AssertConfirmationFails(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        BaseError error) => AssertConfirmationFails(
            TransactionData.PlanTransaction(subcategory, paymentMethod, wallet).Value,
            error);

    private static void AssertConfirmationFails(Transaction transaction, BaseError error)
    {
        AssertFails(transaction.Confirm(TransactionDate, 25m, null, null, TransactionData.UpdatedOnUtc), error);

        transaction.Status.Should().Be(TransactionStatus.Planned);
        transaction.TransactionDate.Should().Be(TransactionData.ExpectedDate);
        transaction.Amount.Should().Be(TransactionData.Amount);
        transaction.UpdatedOnUtc.Should().BeNull();
        transaction.DomainEvents.Should().BeEmpty();
    }

    private static void AssertUnpaidEvent(Transaction transaction)
    {
        var domainEvent = AssertDomainEventWasPublished<TransactionUnpaidEvent>(transaction);
        domainEvent.TransactionId.Should().Be(transaction.Id);
        domainEvent.PaymentDate.Should().Be(TransactionDate);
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
