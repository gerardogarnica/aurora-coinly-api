using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.SavingsContributions;

// What a person expects to move every month to a savings wallet, in its currency
public sealed class SavingsContribution : RecurringAmount
{
    public Guid WalletId { get; private set; }
    public Wallet Wallet { get; private set; } = null!;

    private SavingsContribution() { } // EF Core

    private SavingsContribution(
        Guid id,
        Guid userId,
        Wallet wallet,
        Money amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateTime createdOnUtc) : base(id, userId, amount, startMonth, lastMonth, createdOnUtc)
    {
        WalletId = wallet.Id;
        Wallet = wallet;
    }

    public static Result<SavingsContribution> Create(
        Guid userId,
        Wallet wallet,
        decimal amount,
        DateOnly startMonth,
        DateOnly? lastMonth,
        DateOnly today,
        DateTime createdOnUtc)
    {
        var contribution = new SavingsContribution(
            Guid.NewGuid(),
            userId,
            wallet,
            new Money(amount, wallet.Balance.Currency),
            startMonth,
            lastMonth,
            createdOnUtc);

        BaseError? error = contribution.ValidateCreation(today);

        return error is null ? contribution : Result.Fail<SavingsContribution>(error);
    }

    // What goes to a wallet for occasional expenses comes from the annual goals, so planning it here would count it twice
    protected override BaseError? ValidateTarget()
    {
        if (Wallet.IsArchived)
        {
            return WalletErrors.IsArchived;
        }

        return Wallet.Type is WalletType.Savings && Wallet.Purpose is not SavingsPurpose.OccasionalExpenses
            ? null
            : SavingsContributionErrors.WalletNotAllowed;
    }
}
