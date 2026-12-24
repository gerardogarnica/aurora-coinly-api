using System.Runtime.CompilerServices;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Wallets;

internal static class WalletData
{
    public const string Name = "Name of the wallet";
    public static readonly Money InitialBalance = new(100.0m, Currency.Usd);
    public const bool AllowNegative = false;
    public const SavingsPurpose Purpose = SavingsPurpose.EmergencyFund;
    public const string? Notes = "Notes of the wallet";
    public static readonly DateOnly OpenedOn = new(2026, 3, 1);
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static Icon Icon => Icon.Create("wallet").Value;
    public static Color Color => Color.Create("#000000").Value;

    public static Wallet GetWallet() => GetWallet(InitialBalance, AllowNegative);

    public static Wallet GetWallet(Money initialBalance, bool allowNegative) =>
        CreateWallet(WalletType.Daily, null, initialBalance, allowNegative).Value;

    public static Wallet GetEmptyWallet() => GetWallet(Money.Zero(Currency.Usd), AllowNegative);

    public static Wallet GetSavingsWallet() => GetSavingsWallet(InitialBalance);

    public static Wallet GetSavingsWallet(Money initialBalance) =>
        CreateWallet(WalletType.Savings, Purpose, initialBalance, false).Value;

    public static Wallet GetArchivedWallet()
    {
        Wallet wallet = GetEmptyWallet();
        wallet.Archive(CreatedOnUtc);

        return wallet;
    }

    public static Result<Wallet> CreateWallet(
        WalletType type,
        SavingsPurpose? purpose,
        Money initialBalance,
        bool allowNegative,
        string name = Name) => Wallet.Create(
            UserData.GetUser().Id,
            name,
            initialBalance,
            type,
            purpose,
            allowNegative,
            Icon,
            Color,
            Notes,
            OpenedOn,
            CreatedOnUtc);

    // Only EF Core fills Wallet.Methods, so a test that needs them loaded adds them to the backing field
    public static void AttachPaymentMethod(Wallet wallet, PaymentMethod paymentMethod) =>
        GetMethods(wallet).Add(paymentMethod);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_methods")]
    private static extern ref List<PaymentMethod> GetMethods(Wallet wallet);
}