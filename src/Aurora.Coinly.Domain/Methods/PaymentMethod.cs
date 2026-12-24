using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.Methods;

public sealed class PaymentMethod : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public bool IsDefault { get; private set; }
    public PaymentMethodType Type { get; private set; }
    public Guid? WalletId { get; private set; }
    public BillingCycle? BillingCycle { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public Wallet? Wallet { get; private set; }

    private PaymentMethod() : base(Guid.Empty) { } // EF Core

    private PaymentMethod(
        Guid id,
        Guid userId,
        string name,
        bool isDefault,
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime createdOnUtc) : base(id)
    {
        UserId = userId;
        Name = name;
        IsDefault = isDefault;
        Type = type;
        WalletId = wallet?.Id;
        Wallet = wallet;
        BillingCycle = billingCycle;
        Notes = notes;
        IsArchived = false;
        CreatedOnUtc = createdOnUtc;
    }

    public static Result<PaymentMethod> Create(
        Guid userId,
        string name,
        bool isDefault,
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime createdOnUtc)
    {
        BaseError? error = ValidateName(name) ?? ValidateTypeData(type, wallet, billingCycle);
        if (error is not null)
        {
            return Result.Fail<PaymentMethod>(error);
        }

        return new PaymentMethod(
            Guid.NewGuid(),
            userId,
            name.Trim(),
            isDefault,
            type,
            wallet,
            billingCycle,
            notes,
            createdOnUtc);
    }

    public Result<PaymentMethod> Update(
        string name,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string? notes,
        DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        BaseError? error = ValidateName(name) ?? ValidateTypeData(Type, wallet, billingCycle);
        if (error is not null)
        {
            return Result.Fail<PaymentMethod>(error);
        }

        Name = name.Trim();
        WalletId = wallet?.Id;
        Wallet = wallet;
        BillingCycle = billingCycle;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> Archive(DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsArchived = true;
        IsDefault = false;
        ArchivedOnUtc = archivedOnUtc;
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    // The current wallet must be loaded: an immediate method can't come back with an archived one
    public Result<PaymentMethod> Reactivate(Wallet? wallet, DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsNotArchived);
        }

        Wallet? reactivationWallet = wallet ?? Wallet;

        BaseError? walletError = ValidateWallet(Type, reactivationWallet);
        if (walletError is not null)
        {
            return Result.Fail<PaymentMethod>(walletError);
        }

        WalletId = reactivationWallet?.Id;
        Wallet = reactivationWallet;
        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> SetAsDefault(DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsDefault = true;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<PaymentMethod> SetAsNotDefault(DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<PaymentMethod>(PaymentMethodErrors.IsArchived);
        }

        IsDefault = false;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public DateOnly GetMaxPaymentDate(DateOnly transactionDate) =>
        Type is PaymentMethodType.Credit && BillingCycle is not null
            ? BillingCycle.GetMaxPaymentDate(transactionDate)
            : transactionDate;

    private static BaseError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return PaymentMethodErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? PaymentMethodErrors.NameTooLong : null;
    }

    private static BaseError? ValidateTypeData(
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle) =>
        ValidateWallet(type, wallet) ?? ValidateBillingCycle(type, billingCycle);

    private static BaseError? ValidateWallet(PaymentMethodType type, Wallet? wallet)
    {
        if (type is PaymentMethodType.Credit)
        {
            return wallet is null ? null : PaymentMethodErrors.WalletNotAllowed;
        }

        if (wallet is null)
        {
            return PaymentMethodErrors.WalletRequired;
        }

        if (wallet.IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return wallet.Type is WalletType.Savings ? WalletErrors.SavingsCannotPay : null;
    }

    private static BaseError? ValidateBillingCycle(PaymentMethodType type, BillingCycle? billingCycle)
    {
        if (type is PaymentMethodType.Credit)
        {
            return billingCycle is null ? PaymentMethodErrors.BillingCycleRequired : null;
        }

        return billingCycle is null ? null : PaymentMethodErrors.BillingCycleNotAllowed;
    }
}
