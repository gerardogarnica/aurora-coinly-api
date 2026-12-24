namespace Aurora.Coinly.Domain.Wallets;

public sealed class WalletHistory
{
    public const int MaxDescriptionLength = 100;

    public Guid Id { get; private set; }
    public Guid WalletId { get; private set; }
    public Guid? TransactionId { get; private set; }
    public Guid? CounterpartWalletId { get; private set; }
    public WalletHistoryType Type { get; private set; }
    public string Description { get; private set; }
    public DateOnly Date { get; private set; }
    public Money Amount { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public Wallet? CounterpartWallet { get; private set; }

    private WalletHistory() { } // EF Core

    private WalletHistory(
        Guid id,
        Guid walletId,
        Guid? transactionId,
        Wallet? counterpartWallet,
        WalletHistoryType type,
        string description,
        DateOnly date,
        Money amount,
        DateTime createdOnUtc)
    {
        Id = id;
        WalletId = walletId;
        TransactionId = transactionId;
        CounterpartWalletId = counterpartWallet?.Id;
        CounterpartWallet = counterpartWallet;
        Type = type;
        Description = description;
        Date = date;
        Amount = amount;
        CreatedOnUtc = createdOnUtc;
    }

    // The amount is signed: positive when the money enters the wallet, negative when it leaves
    internal static WalletHistory Create(
        Guid walletId,
        Guid? transactionId,
        Wallet? counterpartWallet,
        WalletHistoryType type,
        string description,
        DateOnly date,
        Money amount,
        DateTime createdOnUtc) => new(
            Guid.NewGuid(),
            walletId,
            transactionId,
            counterpartWallet,
            type,
            description,
            date,
            amount,
            createdOnUtc);
}