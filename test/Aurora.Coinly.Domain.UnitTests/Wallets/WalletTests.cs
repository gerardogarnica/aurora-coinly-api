using Aurora.Coinly.Domain.UnitTests.Categories;
using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Transactions;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Wallets;

public class WalletTests : BaseTest
{
    private static readonly DateOnly OperationDate = new(2026, 3, 10);
    private static readonly DateOnly RevertedOn = new(2026, 3, 15);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_Should_SetProperties_WhenTypeIsDaily(bool allowNegative)
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, allowNegative);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Id.Should().NotBeEmpty();
        result.Value.Name.Should().Be(WalletData.Name);
        result.Value.Balance.Should().Be(WalletData.InitialBalance);
        result.Value.Type.Should().Be(WalletType.Daily);
        result.Value.Purpose.Should().BeNull();
        result.Value.AllowNegative.Should().Be(allowNegative);
        result.Value.Icon.Should().Be(WalletData.Icon);
        result.Value.Color.Should().Be(WalletData.Color);
        result.Value.Notes.Should().Be(WalletData.Notes);
        result.Value.OpenedOn.Should().Be(WalletData.OpenedOn);
        result.Value.LastOperationOn.Should().Be(WalletData.OpenedOn);
        result.Value.CreatedOnUtc.Should().Be(WalletData.CreatedOnUtc);
        result.Value.UpdatedOnUtc.Should().BeNull();
        result.Value.IsArchived.Should().BeFalse();
        result.Value.ArchivedOnUtc.Should().BeNull();
    }

    [Fact]
    public void Create_Should_SetPurpose_WhenTypeIsSavings()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, SavingsPurpose.SpecificGoal, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(WalletType.Savings);
        result.Value.Purpose.Should().Be(SavingsPurpose.SpecificGoal);
        result.Value.AllowNegative.Should().BeFalse();
    }

    [Fact]
    public void Create_Should_AddInitialBalanceOperation()
    {
        // Arrange

        // Act
        var wallet = WalletData.GetWallet();

        // Assert
        var operation = wallet.Operations.Should().ContainSingle().Subject;
        operation.WalletId.Should().Be(wallet.Id);
        operation.Type.Should().Be(WalletHistoryType.InitialBalance);
        operation.Amount.Should().Be(WalletData.InitialBalance);
        operation.Description.Should().Be("Initial balance");
        operation.Date.Should().Be(WalletData.OpenedOn);
        operation.TransactionId.Should().BeNull();
        operation.CounterpartWalletId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_TrimName()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, "  Banco  ");

        // Assert
        result.Value.Name.Should().Be("Banco");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenNameIsEmpty(string name)
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NameRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsTooLong()
    {
        // Arrange
        string name = new('a', Wallet.MaxNameLength + 1);

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, WalletData.InitialBalance, false, name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NameTooLong);
    }

    [Fact]
    public void Create_Should_Fail_WhenDailyHasPurpose()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, WalletData.Purpose, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenSavingsHasNoPurpose()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, null, WalletData.InitialBalance, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenSavingsAllowsNegative()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Savings, WalletData.Purpose, WalletData.InitialBalance, true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenInitialBalanceIsNegative()
    {
        // Arrange

        // Act
        var result = WalletData.CreateWallet(WalletType.Daily, null, new Money(-1.0m, Currency.Usd), true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
    }

    [Fact]
    public void Update_Should_SetProperties_WhenTypeIsDaily()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var icon = Icon.Create("landmark").Value;
        var color = Color.Create("#FF5733").Value;

        // Act
        var result = wallet.Update("  Updated name  ", null, true, icon, color, "Updated notes", WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Name.Should().Be("Updated name");
        wallet.AllowNegative.Should().BeTrue();
        wallet.Icon.Should().Be(icon);
        wallet.Color.Should().Be(color);
        wallet.Notes.Should().Be("Updated notes");
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Type.Should().Be(WalletType.Daily);
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void Update_Should_ChangePurpose_WhenTypeIsSavings()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, SavingsPurpose.LongTerm, false);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Purpose.Should().Be(SavingsPurpose.LongTerm);
    }

    [Fact]
    public void Update_Should_Fail_WhenDailyHasPurpose()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = Update(wallet, WalletData.Purpose, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeNotAllowed);
        wallet.Purpose.Should().BeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenSavingsHasNoPurpose()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, null, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.PurposeRequired);
        wallet.Purpose.Should().Be(WalletData.Purpose);
    }

    [Fact]
    public void Update_Should_Fail_WhenSavingsAllowsNegative()
    {
        // Arrange
        var wallet = WalletData.GetSavingsWallet();

        // Act
        var result = Update(wallet, WalletData.Purpose, true);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.NegativeBalanceNotAllowed);
        wallet.AllowNegative.Should().BeFalse();
    }

    [Fact]
    public void Update_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetArchivedWallet();

        // Act
        var result = Update(wallet, null, false);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
    }

    [Theory]
    [InlineData(WalletType.Daily)]
    [InlineData(WalletType.Savings)]
    public void Deposit_Should_IncreaseBalance_WhenIncomeIsPaid(WalletType type)
    {
        // Arrange
        var wallet = GetWallet(type);
        var income = GetTransaction(TransactionType.Income);

        // Act
        var result = income.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(110.0m, Currency.Usd));
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);

        var operation = wallet.Operations.Last();
        operation.Type.Should().Be(WalletHistoryType.Income);
        operation.Amount.Should().Be(new Money(10.0m, Currency.Usd));
        operation.Description.Should().Be(TransactionData.Description);
        operation.Date.Should().Be(OperationDate);
        operation.TransactionId.Should().Be(income.Id);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Fact]
    public void Deposit_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Deposit(GetTransaction(TransactionType.Income), WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
    }

    [Fact]
    public void Withdraw_Should_DecreaseBalance_WhenExpenseIsPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var expense = GetTransaction(TransactionType.Expense);

        // Act
        var result = expense.Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(90.0m, Currency.Usd));

        var operation = wallet.Operations.Last();
        operation.Type.Should().Be(WalletHistoryType.Expense);
        operation.Amount.Should().Be(new Money(-10.0m, Currency.Usd));
        operation.TransactionId.Should().Be(expense.Id);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Fact]
    public void Withdraw_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Withdraw(GetTransaction(TransactionType.Expense), WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
    }

    [Theory]
    [InlineData(WalletHistoryType.Voided)]
    [InlineData(WalletHistoryType.PaymentUndone)]
    public void Revert_Should_ReturnTheMoney_WhenExpenseWasPaid(WalletHistoryType type)
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);

        // Act
        var result = wallet.Revert(transaction, type, RevertedOn, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.LastOperationOn.Should().Be(RevertedOn);
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Operations.Should().HaveCount(3);
        var operation = wallet.Operations.Single(x => x.Type == type);
        operation.Amount.Should().Be(TransactionData.Amount);
        operation.TransactionId.Should().Be(transaction.Id);
        operation.Description.Should().Be(TransactionData.Description);
        operation.Date.Should().Be(RevertedOn);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Theory]
    [InlineData(WalletType.Daily)]
    [InlineData(WalletType.Savings)]
    public void Revert_Should_TakeTheMoneyOut_WhenIncomeWasPaid(WalletType walletType)
    {
        // Arrange
        var wallet = GetWallet(walletType);
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);

        // Act
        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(WalletData.InitialBalance);
        wallet.Operations.Should().ContainSingle(x => x.Type == WalletHistoryType.Voided && x.Amount.Amount == -10m);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Revert_Should_CheckTheBalance_WhenIncomeWasAlreadySpent(bool allowNegative)
    {
        // Arrange: 10 USD come in and 5 USD are left
        var wallet = WalletData.GetWallet(Money.Zero(Currency.Usd), allowNegative);
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Income, wallet);
        wallet.AdjustBalance(new Money(5m, Currency.Usd), null, OperationDate, WalletData.UpdatedOnUtc);

        // Act
        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().Be(allowNegative);
        wallet.Balance.Should().Be(new Money(allowNegative ? -5m : 5m, Currency.Usd));
        result.Error.Should().Be(allowNegative ? BaseError.None : WalletErrors.InsufficientFunds);
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Fact]
    public void Revert_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetWallet(TransactionData.Amount, false);
        var transaction = TransactionData.GetPaidTransaction(TransactionType.Expense, wallet);
        wallet.Archive(WalletData.UpdatedOnUtc);

        // Act
        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        wallet.Balance.IsZero().Should().BeTrue();
        wallet.Operations.Should().HaveCount(2);
    }

    [Fact]
    public void Revert_Should_Fail_WhenTransactionIsNotPaid()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var transaction = TransactionData.GetTransaction(CategoryData.GetCategory(), PaymentMethodData.GetPaymentMethod());

        // Act
        var result = wallet.Revert(transaction, WalletHistoryType.Voided, RevertedOn, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(TransactionErrors.NotPaid);
        wallet.Operations.Should().ContainSingle();
    }

    [Fact]
    public void LastOperationOn_Should_NotGoBack_WhenOperationIsOlder()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate.AddDays(5), WalletData.UpdatedOnUtc);

        // Act
        GetTransaction(TransactionType.Income).Pay(wallet, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        wallet.Operations.Last().Date.Should().Be(OperationDate);
        wallet.LastOperationOn.Should().Be(OperationDate.AddDays(5));
    }

    [Theory]
    [InlineData(WalletType.Daily, WalletType.Savings)]
    [InlineData(WalletType.Savings, WalletType.Daily)]
    [InlineData(WalletType.Daily, WalletType.Daily)]
    [InlineData(WalletType.Savings, WalletType.Savings)]
    public void TransferTo_Should_MoveMoneyBetweenWallets(WalletType sourceType, WalletType destinationType)
    {
        // Arrange
        var source = GetWallet(sourceType);
        var destination = GetWallet(destinationType);

        // Act
        var result = source.TransferTo(destination, new Money(40.0m, Currency.Usd), OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        source.Balance.Should().Be(new Money(60.0m, Currency.Usd));
        destination.Balance.Should().Be(new Money(140.0m, Currency.Usd));
        source.LastOperationOn.Should().Be(OperationDate);
        destination.LastOperationOn.Should().Be(OperationDate);
        source.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        destination.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        source.DomainEvents.Should().BeEmpty();
        destination.DomainEvents.Should().BeEmpty();
        AssertHistoryAddsUpToBalance(source);
        AssertHistoryAddsUpToBalance(destination);
    }

    [Fact]
    public void TransferTo_Should_NameTheOtherWallet_WhenAddingOperations()
    {
        // Arrange
        var source = WalletData.GetWallet();
        var destination = WalletData.GetSavingsWallet();

        // Act
        source.TransferTo(destination, new Money(40.0m, Currency.Usd), OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        var outgoing = source.Operations.Last();
        outgoing.Type.Should().Be(WalletHistoryType.Transfer);
        outgoing.Amount.Should().Be(new Money(-40.0m, Currency.Usd));
        outgoing.Description.Should().Be("Transfer");
        outgoing.Date.Should().Be(OperationDate);
        outgoing.CounterpartWalletId.Should().Be(destination.Id);
        outgoing.TransactionId.Should().BeNull();

        var incoming = destination.Operations.Last();
        incoming.Type.Should().Be(WalletHistoryType.Transfer);
        incoming.Amount.Should().Be(new Money(40.0m, Currency.Usd));
        incoming.CounterpartWalletId.Should().Be(source.Id);
    }

    [Fact]
    public void TransferTo_Should_LeaveNegativeBalance_WhenSourceAllowsNegative()
    {
        // Arrange
        var source = WalletData.GetWallet(WalletData.InitialBalance, true);

        // Act
        var result = source.TransferTo(
            WalletData.GetSavingsWallet(),
            new Money(150.0m, Currency.Usd),
            OperationDate,
            WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        source.Balance.Should().Be(new Money(-50.0m, Currency.Usd));
    }

    [Theory]
    [InlineData(WalletType.Daily)]
    [InlineData(WalletType.Savings)]
    public void TransferTo_Should_Fail_WhenSourceHasInsufficientFunds(WalletType sourceType)
    {
        // Arrange
        var source = GetWallet(sourceType);

        // Act & Assert
        AssertTransferFails(source, WalletData.GetWallet(), new Money(100.01m, Currency.Usd), WalletErrors.InsufficientFunds);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-10.0)]
    public void TransferTo_Should_Fail_WhenAmountIsNotPositive(double amount)
    {
        // Arrange
        var source = WalletData.GetWallet();

        // Act & Assert
        AssertTransferFails(source, WalletData.GetWallet(), new Money((decimal)amount, Currency.Usd), WalletErrors.InvalidTransferAmount);
    }

    [Fact]
    public void TransferTo_Should_Fail_WhenWalletsAreTheSame()
    {
        // Arrange
        var source = WalletData.GetWallet();

        // Act & Assert
        AssertTransferFails(source, source, new Money(10.0m, Currency.Usd), WalletErrors.SameWalletTransfer);
    }

    [Fact]
    public void TransferTo_Should_Fail_WhenCurrenciesAreDifferent()
    {
        // Arrange
        var source = WalletData.GetWallet();
        var destination = WalletData.GetWallet(new Money(100.0m, Currency.Eur), false);

        // Act & Assert
        AssertTransferFails(source, destination, new Money(10.0m, Currency.Usd), WalletErrors.CurrenciesNotMatch);
    }

    [Fact]
    public void TransferTo_Should_Fail_WhenSourceIsArchived()
    {
        // Arrange
        var source = WalletData.GetArchivedWallet();

        // Act & Assert
        AssertTransferFails(source, WalletData.GetWallet(), new Money(10.0m, Currency.Usd), WalletErrors.IsArchived);
    }

    [Fact]
    public void TransferTo_Should_Fail_WhenDestinationIsArchived()
    {
        // Arrange
        var source = WalletData.GetWallet();

        // Act & Assert
        AssertTransferFails(source, WalletData.GetArchivedWallet(), new Money(10.0m, Currency.Usd), WalletErrors.IsArchived);
    }

    [Theory]
    [InlineData(WalletType.Daily, 85.0)]
    [InlineData(WalletType.Daily, 0.0)]
    [InlineData(WalletType.Savings, 130.5)]
    public void AdjustBalance_Should_SetBalanceAndRecordDifference(WalletType type, double balance)
    {
        // Arrange
        var wallet = GetWallet(type);
        var newBalance = new Money((decimal)balance, Currency.Usd);

        // Act
        var result = wallet.AdjustBalance(newBalance, "  Gastos menores  ", OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(newBalance);
        wallet.LastOperationOn.Should().Be(OperationDate);
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.DomainEvents.Should().BeEmpty();

        var operation = wallet.Operations.Last();
        operation.Type.Should().Be(WalletHistoryType.Adjustment);
        operation.Amount.Should().Be(newBalance - WalletData.InitialBalance);
        operation.Description.Should().Be("Gastos menores");
        operation.Date.Should().Be(OperationDate);
        operation.TransactionId.Should().BeNull();
        operation.CounterpartWalletId.Should().BeNull();
        AssertHistoryAddsUpToBalance(wallet);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void AdjustBalance_Should_UseDefaultDescription_WhenThereAreNoNotes(string? notes)
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        wallet.AdjustBalance(new Money(85.0m, Currency.Usd), notes, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        wallet.Operations.Last().Description.Should().Be("Balance adjustment");
    }

    [Fact]
    public void AdjustBalance_Should_AcceptNegative_WhenWalletAllowsIt()
    {
        // Arrange
        var wallet = WalletData.GetWallet(WalletData.InitialBalance, true);

        // Act
        var result = wallet.AdjustBalance(new Money(-50.0m, Currency.Usd), null, OperationDate, WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.Balance.Should().Be(new Money(-50.0m, Currency.Usd));
    }

    [Theory]
    [InlineData(WalletType.Daily)]
    [InlineData(WalletType.Savings)]
    public void AdjustBalance_Should_Fail_WhenNegativeIsNotAllowed(WalletType type)
    {
        // Arrange
        var wallet = GetWallet(type);

        // Act & Assert
        AssertAdjustmentFails(wallet, new Money(-50.0m, Currency.Usd), WalletErrors.NegativeBalanceNotAllowed);
    }

    [Fact]
    public void AdjustBalance_Should_Fail_WhenBalanceIsTheSame()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act & Assert
        AssertAdjustmentFails(wallet, WalletData.InitialBalance, WalletErrors.BalanceUnchanged);
    }

    [Fact]
    public void AdjustBalance_Should_Fail_WhenCurrencyIsDifferent()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act & Assert
        AssertAdjustmentFails(wallet, new Money(85.0m, Currency.Eur), WalletErrors.CurrenciesNotMatch);
    }

    [Fact]
    public void AdjustBalance_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetArchivedWallet();

        // Act & Assert
        AssertAdjustmentFails(wallet, new Money(85.0m, Currency.Usd), WalletErrors.IsArchived);
    }

    [Fact]
    public void Archive_Should_SetProperties_WhenBalanceIsZero()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeTrue();
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
        wallet.ArchivedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Operations.Should().ContainSingle();
    }

    [Theory]
    [InlineData(5.0)]
    [InlineData(-5.0)]
    public void Archive_Should_Fail_WhenBalanceIsNotZero(double balance)
    {
        // Arrange: a payment leaves the wallet with the given balance
        var wallet = WalletData.GetWallet(new Money((decimal)balance + TransactionData.Amount.Amount, Currency.Usd), true);
        GetTransaction(TransactionType.Expense).Pay(wallet, OperationDate, WalletData.CreatedOnUtc);

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeFalse();
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
        wallet.IsArchived.Should().BeFalse();
    }

    [Fact]
    public void Archive_Should_Fail_WhenHasActivePaymentMethod()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        WalletData.AttachPaymentMethod(wallet, PaymentMethodData.GetImmediatePaymentMethod(wallet));

        // Act
        bool canBeArchived = wallet.CanBeArchived();
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        canBeArchived.Should().BeFalse();
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.HasActivePaymentMethods);
        wallet.IsArchived.Should().BeFalse();
    }

    [Fact]
    public void Archive_Should_ReportBalanceFirst_WhenBothConditionsFail()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        WalletData.AttachPaymentMethod(wallet, PaymentMethodData.GetImmediatePaymentMethod(wallet));

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.Error.Should().Be(WalletErrors.BalanceNotZero);
    }

    [Fact]
    public void Archive_Should_Succeed_WhenPaymentMethodsAreArchived()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(WalletData.CreatedOnUtc);
        WalletData.AttachPaymentMethod(wallet, paymentMethod);

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetArchivedWallet();

        // Act
        var result = wallet.Archive(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        wallet.ArchivedOnUtc.Should().Be(WalletData.CreatedOnUtc);
    }

    [Fact]
    public void Reactivate_Should_KeepDataAndPaymentMethodsArchived()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(WalletData.CreatedOnUtc);
        WalletData.AttachPaymentMethod(wallet, paymentMethod);
        wallet.Archive(WalletData.CreatedOnUtc);

        // Act
        var result = wallet.Reactivate(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        wallet.IsArchived.Should().BeFalse();
        wallet.ArchivedOnUtc.Should().BeNull();
        wallet.UpdatedOnUtc.Should().Be(WalletData.UpdatedOnUtc);
        wallet.Name.Should().Be(WalletData.Name);
        wallet.Balance.Should().Be(Money.Zero(Currency.Usd));
        paymentMethod.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenWalletIsActive()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = wallet.Reactivate(WalletData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsNotArchived);
    }

    private static Result<Wallet> Update(Wallet wallet, SavingsPurpose? purpose, bool allowNegative) => wallet.Update(
        WalletData.Name,
        purpose,
        allowNegative,
        WalletData.Icon,
        WalletData.Color,
        WalletData.Notes,
        WalletData.UpdatedOnUtc);

    private static Wallet GetWallet(WalletType type) =>
        type is WalletType.Daily ? WalletData.GetWallet() : WalletData.GetSavingsWallet();

    private static void AssertTransferFails(Wallet source, Wallet destination, Money amount, BaseError error)
    {
        Money sourceBalance = source.Balance;
        Money destinationBalance = destination.Balance;

        var result = source.TransferTo(destination, amount, OperationDate, WalletData.UpdatedOnUtc);

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        source.Balance.Should().Be(sourceBalance);
        destination.Balance.Should().Be(destinationBalance);
        source.Operations.Should().ContainSingle();
        destination.Operations.Should().ContainSingle();
    }

    private static void AssertAdjustmentFails(Wallet wallet, Money balance, BaseError error)
    {
        Money previousBalance = wallet.Balance;

        var result = wallet.AdjustBalance(balance, null, OperationDate, WalletData.UpdatedOnUtc);

        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        wallet.Balance.Should().Be(previousBalance);
        wallet.Operations.Should().ContainSingle();
    }

    private static Transaction GetTransaction(TransactionType type) => TransactionData.CreateTransaction(
        CategoryData.GetCategory(type).Subcategories.First(),
        null,
        WalletData.OpenedOn).Value;

    private static void AssertHistoryAddsUpToBalance(Wallet wallet) =>
        wallet.Operations.Sum(x => x.Amount.Amount).Should().Be(wallet.Balance.Amount);
}