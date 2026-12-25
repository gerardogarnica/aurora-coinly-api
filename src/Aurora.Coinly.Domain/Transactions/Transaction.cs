using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Methods;
using Aurora.Coinly.Domain.Transactions.Events;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.Transactions;

public sealed class Transaction : BaseEntity
{
    public const int MaxDescriptionLength = 100;
    public const int MaxNotesLength = 1000;

    public Guid UserId { get; private set; }
    public string Description { get; private set; }
    public Guid SubcategoryId { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public DateOnly MaxPaymentDate { get; private set; }
    public DateOnly? PaymentDate { get; private set; }
    public TransactionType Type => Subcategory.Type;
    public bool IsPaid => Status == TransactionStatus.Paid;
    public Money Amount { get; private set; }
    public Guid? PaymentMethodId { get; private set; }
    public Guid? WalletId { get; private set; }
    public TransactionStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? PaidOnUtc { get; private set; }
    public DateTime? VoidedOnUtc { get; private set; }
    public Subcategory Subcategory { get; private set; } = null!;
    public PaymentMethod? PaymentMethod { get; private set; }
    public Wallet? Wallet { get; private set; }

    private Transaction() : base(Guid.Empty) { } // EF Core

    private Transaction(
        Guid id,
        Guid userId,
        string description,
        Subcategory subcategory,
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Description = description;
        Notes = notes;
        CreatedOnUtc = createdOnUtc;
        Status = TransactionStatus.Planned;
        SetSubcategory(subcategory);
        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
    }

    // Registers something that already happened: it is left paid, or pending when a credit method is used
    public static Result<Transaction> Create(
        Guid userId,
        TransactionType type,
        string description,
        Subcategory subcategory,
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateDescription(description)
            ?? ValidateSubcategory(type, subcategory)
            ?? ValidatePaymentSource(type, paymentMethod, wallet, isRequired: true)
            ?? ValidateIsActive(paymentMethod, wallet);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        Transaction transaction = new(
            Guid.NewGuid(),
            userId,
            description.Trim(),
            subcategory,
            transactionDate,
            amount,
            paymentMethod,
            wallet,
            notes,
            createdOnUtc);

        return transaction.Settle(transactionDate, amount, paymentMethod, wallet, createdOnUtc);
    }

    // Writes down something that hasn't happened yet: it moves no money, and TransactionDate is the expected date
    public static Result<Transaction> Plan(
        Guid userId,
        TransactionType type,
        string description,
        Subcategory subcategory,
        DateOnly expectedDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateDescription(description)
            ?? ValidateSubcategory(type, subcategory)
            ?? ValidatePaymentSource(type, paymentMethod, wallet, isRequired: false)
            ?? ValidateIsActive(paymentMethod, wallet);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        return new Transaction(
            Guid.NewGuid(),
            userId,
            description.Trim(),
            subcategory,
            expectedDate,
            amount,
            paymentMethod,
            wallet,
            notes,
            createdOnUtc);
    }

    // The same rules as Create, with the real date and amount. Without other method or wallet, the planned one is used
    public Result<Transaction> Confirm(
        DateOnly transactionDate,
        decimal amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateTime confirmedOnUtc)
    {
        if (Status is not TransactionStatus.Planned)
        {
            return Result.Fail<Transaction>(TransactionErrors.NotPlanned);
        }

        PaymentMethod? confirmedMethod = paymentMethod ?? PaymentMethod;
        Wallet? confirmedWallet = wallet ?? Wallet;

        BaseError? error = ValidateSubcategory(Type, Subcategory)
            ?? ValidatePaymentSource(Type, confirmedMethod, confirmedWallet, isRequired: true)
            ?? ValidateIsActive(confirmedMethod, confirmedWallet);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        Result<Transaction> result = Settle(
            transactionDate,
            new Money(amount, Amount.Currency),
            confirmedMethod,
            confirmedWallet,
            confirmedOnUtc);

        if (result.IsSuccessful)
        {
            UpdatedOnUtc = confirmedOnUtc;
        }

        return result;
    }

    // Only tells whether it can be deleted: it never happened, so nothing refers to it
    public Result Discard() => Status is TransactionStatus.Planned
        ? Result.Ok()
        : Result.Fail(TransactionErrors.NotPlanned);

    public Result<Transaction> Pay(Wallet wallet, DateOnly paymentDate, DateTime paidOnUtc)
    {
        if (Status is not TransactionStatus.Pending)
        {
            return Result.Fail<Transaction>(TransactionErrors.NotPending);
        }

        BaseError? error = ValidateMovement(wallet, Amount);
        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        if (paymentDate < TransactionDate)
        {
            return Result.Fail<Transaction>(TransactionErrors.InvalidPaymentDate(TransactionDate));
        }

        ApplyPayment(wallet, paymentDate, paidOnUtc);

        return this;
    }

    // What can change depends on the status: everything when planned or pending; when paid, only what moves no money
    public Result<Transaction> Update(
        string description,
        Subcategory subcategory,
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        string? notes,
        DateOnly today,
        DateTime updatedOnUtc)
    {
        if (Status is TransactionStatus.Voided)
        {
            return Result.Fail<Transaction>(TransactionErrors.IsVoided);
        }

        BaseError? error = ValidateDescription(description)
            ?? ValidateNewSubcategory(subcategory)
            ?? ValidateNewPaymentData(transactionDate, amount, paymentMethod, wallet, today);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        bool changesCategory = subcategory.CategoryId != Subcategory.CategoryId;

        Description = description.Trim();
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;
        SetSubcategory(subcategory);

        if (!IsPaid)
        {
            UpdatePaymentData(transactionDate, amount, paymentMethod, wallet);
        }
        else if (changesCategory)
        {
            AddDomainEvent(new TransactionRecategorizedEvent(Id));
        }

        return this;
    }

    // Needs Wallet loaded when it is paid
    public Result<Transaction> Void(DateOnly voidedOn, DateTime voidedOnUtc)
    {
        if (Status is TransactionStatus.Planned)
        {
            return Result.Fail<Transaction>(TransactionErrors.IsPlanned);
        }

        if (Status is TransactionStatus.Voided)
        {
            return Result.Fail<Transaction>(TransactionErrors.IsVoided);
        }

        if (IsPaid)
        {
            Result<Wallet> result = Wallet!.Revert(this, WalletHistoryType.Voided, voidedOn, voidedOnUtc);
            if (!result.IsSuccessful)
            {
                return Result.Fail<Transaction>(result.Error);
            }

            AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));
        }

        // It keeps its wallet and payment date, so it can still be found by them
        Status = TransactionStatus.Voided;
        VoidedOnUtc = voidedOnUtc;

        return this;
    }

    // Needs Wallet and PaymentMethod loaded
    public Result<Transaction> UndoPayment(DateOnly undoneOn, DateTime updatedOnUtc)
    {
        if (!IsPaid)
        {
            return Result.Fail<Transaction>(TransactionErrors.NotPaid);
        }

        if (PaymentMethod?.Type is not PaymentMethodType.Credit)
        {
            return Result.Fail<Transaction>(TransactionErrors.PaymentNotReversible);
        }

        Result<Wallet> result = Wallet!.Revert(this, WalletHistoryType.PaymentUndone, undoneOn, updatedOnUtc);
        if (!result.IsSuccessful)
        {
            return Result.Fail<Transaction>(result.Error);
        }

        AddDomainEvent(new TransactionUnpaidEvent(Id, PaymentDate!.Value));

        Status = TransactionStatus.Pending;
        PaymentDate = null;
        PaidOnUtc = null;
        WalletId = null;
        Wallet = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    // A credit expense waits for its payment; an immediate one is paid from the wallet of its method, and an income in its own
    private Result<Transaction> Settle(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateTime settledOnUtc)
    {
        if (paymentMethod?.Type is PaymentMethodType.Credit)
        {
            SetPaymentData(transactionDate, amount, paymentMethod, null);
            MaxPaymentDate = paymentMethod.GetMaxPaymentDate(transactionDate);
            Status = TransactionStatus.Pending;

            return this;
        }

        Wallet? payingWallet = paymentMethod is null ? wallet : paymentMethod.Wallet;
        BaseError? error = payingWallet is null
            ? PaymentMethodErrors.WalletRequired
            : ValidateMovement(payingWallet, amount);

        if (error is not null)
        {
            return Result.Fail<Transaction>(error);
        }

        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
        ApplyPayment(payingWallet!, transactionDate, settledOnUtc);

        return this;
    }

    private void ApplyPayment(Wallet wallet, DateOnly paymentDate, DateTime paidOnUtc)
    {
        Status = TransactionStatus.Paid;
        PaymentDate = paymentDate;
        PaidOnUtc = paidOnUtc;
        WalletId = wallet.Id;
        Wallet = wallet;

        if (Type is TransactionType.Income)
        {
            wallet.Deposit(this, paidOnUtc);
        }
        else
        {
            wallet.Withdraw(this, paidOnUtc);
        }

        AddDomainEvent(new TransactionPaidEvent(Id));
    }

    private void SetSubcategory(Subcategory subcategory)
    {
        SubcategoryId = subcategory.Id;
        Subcategory = subcategory;
    }

    private void SetPaymentData(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet)
    {
        TransactionDate = transactionDate;
        MaxPaymentDate = transactionDate;
        Amount = amount;
        PaymentMethodId = paymentMethod?.Id;
        PaymentMethod = paymentMethod;
        WalletId = wallet?.Id;
        Wallet = wallet;
    }

    private void UpdatePaymentData(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet)
    {
        // The maximum date of a pending expense only moves when what it depends on changes
        bool keepsMaxPaymentDate = Status is TransactionStatus.Pending
            && transactionDate == TransactionDate
            && paymentMethod?.Id == PaymentMethodId;

        DateOnly maxPaymentDate = keepsMaxPaymentDate ? MaxPaymentDate : GetMaxPaymentDate(transactionDate, paymentMethod);

        SetPaymentData(transactionDate, amount, paymentMethod, wallet);
        MaxPaymentDate = maxPaymentDate;
    }

    // Until it is confirmed, the maximum date of a planned one is its expected date
    private DateOnly GetMaxPaymentDate(DateOnly transactionDate, PaymentMethod? paymentMethod) =>
        Status is TransactionStatus.Pending && paymentMethod is not null
            ? paymentMethod.GetMaxPaymentDate(transactionDate)
            : transactionDate;

    private BaseError? ValidateNewSubcategory(Subcategory subcategory)
    {
        if (subcategory.Id != SubcategoryId)
        {
            return ValidateSubcategory(Type, subcategory);
        }

        return null;
    }

    private BaseError? ValidateNewPaymentData(
        DateOnly transactionDate,
        Money amount,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        DateOnly today)
    {
        if (IsPaid)
        {
            bool isUnchanged = transactionDate == TransactionDate
                && amount == Amount
                && paymentMethod?.Id == PaymentMethodId
                && wallet?.Id == WalletId;

            return isUnchanged ? null : TransactionErrors.PaidDataNotEditable;
        }

        bool isPending = Status is TransactionStatus.Pending;

        return ValidateNewDate(transactionDate, today)
            ?? ValidatePaymentSource(Type, paymentMethod, wallet, isRequired: isPending)
            ?? ValidateIsCredit(paymentMethod, isPending)
            ?? ValidateIsActive(
                paymentMethod?.Id == PaymentMethodId ? null : paymentMethod,
                wallet?.Id == WalletId ? null : wallet);
    }

    // Today is in UTC, so the person's local day can still be yesterday
    private BaseError? ValidateNewDate(DateOnly transactionDate, DateOnly today)
    {
        if (Status is TransactionStatus.Pending)
        {
            return transactionDate > today ? TransactionErrors.DateInFuture : null;
        }

        return transactionDate != TransactionDate && transactionDate < today.AddDays(-1)
            ? TransactionErrors.ExpectedDateInPast
            : null;
    }

    private static BaseError? ValidateIsCredit(PaymentMethod? paymentMethod, bool isRequired) =>
        isRequired && paymentMethod?.Type is not PaymentMethodType.Credit
            ? TransactionErrors.CreditMethodRequired
            : null;

    private BaseError? ValidateMovement(Wallet wallet, Money amount) => Type is TransactionType.Income
        ? wallet.ValidateDeposit(amount)
        : wallet.ValidateWithdrawal(amount);

    private static BaseError? ValidateDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return TransactionErrors.DescriptionRequired;
        }

        return description.Trim().Length > MaxDescriptionLength ? TransactionErrors.DescriptionTooLong : null;
    }

    private static BaseError? ValidateSubcategory(TransactionType type, Subcategory subcategory)
    {
        if (subcategory.Type != type)
        {
            return CategoryErrors.InvalidType;
        }

        if (subcategory.Category.IsArchived)
        {
            return CategoryErrors.IsArchived;
        }

        return subcategory.IsArchived ? CategoryErrors.SubcategoryIsArchived : null;
    }

    // An expense goes with a payment method and an income with a wallet, never the other way around
    private static BaseError? ValidatePaymentSource(
        TransactionType type,
        PaymentMethod? paymentMethod,
        Wallet? wallet,
        bool isRequired)
    {
        if (type is TransactionType.Income)
        {
            if (paymentMethod is not null)
            {
                return TransactionErrors.PaymentMethodNotAllowed;
            }

            return wallet is null && isRequired ? TransactionErrors.WalletRequired : null;
        }

        if (wallet is not null)
        {
            return TransactionErrors.WalletNotAllowed;
        }

        return paymentMethod is null && isRequired ? TransactionErrors.PaymentMethodRequired : null;
    }

    private static BaseError? ValidateIsActive(PaymentMethod? paymentMethod, Wallet? wallet)
    {
        if (paymentMethod?.IsArchived is true)
        {
            return PaymentMethodErrors.IsArchived;
        }

        return wallet?.IsArchived is true ? WalletErrors.IsArchived : null;
    }
}
