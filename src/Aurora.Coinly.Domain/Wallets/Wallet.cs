using Aurora.Coinly.Domain.Methods;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Wallets;

public sealed class Wallet : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    private const string InitialBalanceDescription = "Initial balance";
    private const string TransferDescription = "Transfer";
    private const string AdjustmentDescription = "Balance adjustment";

    private readonly List<WalletHistory> _operations = [];
    private readonly List<PaymentMethod> _methods = [];

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public Money Balance { get; private set; }
    public WalletType Type { get; private set; }
    public SavingsPurpose? Purpose { get; private set; }
    public bool AllowNegative { get; private set; }
    public Icon Icon { get; private set; }
    public Color Color { get; private set; }
    public DateOnly OpenedOn { get; private set; }
    public DateOnly LastOperationOn { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public IReadOnlyCollection<WalletHistory> Operations => _operations.AsReadOnly();
    public IReadOnlyCollection<PaymentMethod> Methods => _methods.AsReadOnly();

    private Wallet() : base(Guid.Empty) { } // EF Core

    private Wallet(
        Guid id,
        Guid userId,
        string name,
        Currency currency,
        WalletType type,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateOnly openedOn,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        Balance = Money.Zero(currency);
        Type = type;
        Purpose = purpose;
        AllowNegative = allowNegative;
        Icon = icon;
        Color = color;
        Notes = notes;
        OpenedOn = openedOn;
        LastOperationOn = openedOn;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    public static Result<Wallet> Create(
        Guid userId,
        string name,
        Money initialBalance,
        WalletType type,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateOnly openedOn,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateName(name) ?? ValidateTypeData(type, purpose, allowNegative);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        if (initialBalance.Amount < 0)
        {
            return Result.Fail<Wallet>(WalletErrors.NegativeBalanceNotAllowed);
        }

        Wallet wallet = new(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            initialBalance.Currency,
            type,
            purpose,
            allowNegative,
            icon,
            color,
            notes,
            openedOn,
            createdOnUtc);

        wallet.ApplyOperation(
            WalletHistoryType.InitialBalance,
            InitialBalanceDescription,
            initialBalance.Amount,
            openedOn,
            createdOnUtc);

        return wallet;
    }

    public Result<Wallet> Update(
        string name,
        SavingsPurpose? purpose,
        bool allowNegative,
        Icon icon,
        Color color,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Wallet>(WalletErrors.IsArchived);
        }

        BaseError? error = ValidateName(name) ?? ValidateTypeData(Type, purpose, allowNegative);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        Name = name.Trim();
        Purpose = purpose;
        AllowNegative = allowNegative;
        Icon = icon;
        Color = color;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Wallet> Deposit(Transaction transaction, DateTime updatedOnUtc)
    {
        BaseError? error = transaction.IsPaid
            ? ValidateDeposit(transaction.Amount)
            : TransactionErrors.NotPaid;

        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            WalletHistoryType.Income,
            transaction.Description,
            transaction.Amount.Amount,
            transaction.PaymentDate!.Value,
            updatedOnUtc,
            transaction.Id);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Wallet> Withdraw(Transaction transaction, DateTime updatedOnUtc)
    {
        BaseError? error = transaction.IsPaid
            ? ValidateWithdrawal(transaction.Amount)
            : TransactionErrors.NotPaid;

        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            WalletHistoryType.Expense,
            transaction.Description,
            -transaction.Amount.Amount,
            transaction.PaymentDate!.Value,
            updatedOnUtc,
            transaction.Id);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // Puts back what the transaction moved. It isn't a payment, so it also takes money out of a savings wallet
    public Result<Wallet> Revert(
        Transaction transaction,
        WalletHistoryType type,
        DateOnly revertedOn,
        DateTime updatedOnUtc)
    {
        BaseError? error = transaction.IsPaid
            ? ValidateReversal(transaction)
            : TransactionErrors.NotPaid;

        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            type,
            transaction.Description,
            transaction.Type is TransactionType.Income ? -transaction.Amount.Amount : transaction.Amount.Amount,
            revertedOn,
            updatedOnUtc,
            transaction.Id);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // Changes both wallets, so a transfer can't be left halfway
    public Result<Wallet> TransferTo(
        Wallet destination,
        Money amount,
        DateOnly transferredOn,
        DateTime updatedOnUtc)
    {
        BaseError? error = ValidateTransfer(destination, amount);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyTransfer(destination, -amount.Amount, transferredOn, updatedOnUtc);
        destination.ApplyTransfer(this, amount.Amount, transferredOn, updatedOnUtc);

        return this;
    }

    public Result<Wallet> AdjustBalance(
        Money balance,
        string? notes,
        DateOnly adjustedOn,
        DateTime updatedOnUtc)
    {
        BaseError? error = ValidateAdjustment(balance);
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        ApplyOperation(
            WalletHistoryType.Adjustment,
            string.IsNullOrWhiteSpace(notes) ? AdjustmentDescription : notes.Trim(),
            balance.Amount - Balance.Amount,
            adjustedOn,
            updatedOnUtc);

        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // Methods must be loaded: an active method would lose the wallet it pays from
    public Result<Wallet> Archive(DateTime archivedOnUtc)
    {
        BaseError? error = ValidateArchiving();
        if (error is not null)
        {
            return Result.Fail<Wallet>(error);
        }

        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Wallet> Reactivate(DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<Wallet>(WalletErrors.IsNotArchived);
        }

        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public bool CanBeArchived() => ValidateArchiving() is null;

    internal BaseError? ValidateDeposit(Money amount)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return amount.Currency == Balance.Currency ? null : WalletErrors.CurrenciesNotMatch;
    }

    internal BaseError? ValidateWithdrawal(Money amount)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (Type is WalletType.Savings)
        {
            return WalletErrors.SavingsCannotPay;
        }

        if (amount.Currency != Balance.Currency)
        {
            return WalletErrors.CurrenciesNotMatch;
        }

        return HasSufficientFunds(amount) ? null : WalletErrors.InsufficientFunds;
    }

    internal bool HasSufficientFunds(Money amount) => AllowNegative || Balance >= amount;

    private void ApplyTransfer(Wallet counterpart, decimal signedAmount, DateOnly date, DateTime updatedOnUtc)
    {
        ApplyOperation(
            WalletHistoryType.Transfer,
            TransferDescription,
            signedAmount,
            date,
            updatedOnUtc,
            counterpartWallet: counterpart);

        UpdatedOnUtc = updatedOnUtc;
    }

    // Every balance change goes through here, so the history always adds up to the balance
    private void ApplyOperation(
        WalletHistoryType type,
        string description,
        decimal signedAmount,
        DateOnly date,
        DateTime createdOnUtc,
        Guid? transactionId = null,
        Wallet? counterpartWallet = null)
    {
        // A new instance: EF Core doesn't let two entities share an owned value
        Money amount = new(signedAmount, Balance.Currency);

        Balance += amount;

        if (date > LastOperationOn)
        {
            LastOperationOn = date;
        }

        _operations.Add(WalletHistory.Create(
            Id,
            transactionId,
            counterpartWallet,
            type,
            description,
            date,
            amount,
            createdOnUtc));
    }

    private BaseError? ValidateReversal(Transaction transaction)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return transaction.Type is TransactionType.Expense || HasSufficientFunds(transaction.Amount)
            ? null
            : WalletErrors.InsufficientFunds;
    }

    private BaseError? ValidateTransfer(Wallet destination, Money amount)
    {
        if (amount.Amount <= 0)
        {
            return WalletErrors.InvalidTransferAmount;
        }

        if (destination.Id == Id)
        {
            return WalletErrors.SameWalletTransfer;
        }

        if (IsArchived || destination.IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (amount.Currency != Balance.Currency || destination.Balance.Currency != Balance.Currency)
        {
            return WalletErrors.CurrenciesNotMatch;
        }

        return HasSufficientFunds(amount) ? null : WalletErrors.InsufficientFunds;
    }

    private BaseError? ValidateAdjustment(Money balance)
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (balance.Currency != Balance.Currency)
        {
            return WalletErrors.CurrenciesNotMatch;
        }

        if (balance == Balance)
        {
            return WalletErrors.BalanceUnchanged;
        }

        return balance.Amount < 0 && !AllowNegative ? WalletErrors.NegativeBalanceNotAllowed : null;
    }

    private BaseError? ValidateArchiving()
    {
        if (IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        if (!Balance.IsZero())
        {
            return WalletErrors.BalanceNotZero;
        }

        return _methods.Exists(x => !x.IsArchived) ? WalletErrors.HasActivePaymentMethods : null;
    }

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return WalletErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? WalletErrors.NameTooLong : null;
    }

    private static BaseError? ValidateTypeData(WalletType type, SavingsPurpose? purpose, bool allowNegative)
    {
        if (type is WalletType.Daily)
        {
            return purpose is null ? null : WalletErrors.PurposeNotAllowed;
        }

        if (purpose is null)
        {
            return WalletErrors.PurposeRequired;
        }

        return allowNegative ? WalletErrors.NegativeBalanceNotAllowed : null;
    }
}