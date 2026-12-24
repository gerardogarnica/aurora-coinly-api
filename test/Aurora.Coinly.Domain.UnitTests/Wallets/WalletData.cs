using System.Runtime.CompilerServices;
using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Wallets;

internal static class WalletData
{
    public const string Name = "Name of the wallet";
    public static readonly Money AvailableAmount = new(100.0m, Currency.Usd);
    public const WalletType Type = WalletType.Cash;
    public const bool AllowNegative = false;
    public static readonly Color Color = Color.Create("#000000").Value;
    public const string? Notes = "Notes of the category";

    public static Wallet GetWallet() => GetWallet(AvailableAmount, AllowNegative);

    public static Wallet GetWallet(Money availableAmount, bool allowNegative) => Wallet.Create(
        UserData.GetUser().Id,
        Name,
        availableAmount,
        Type,
        allowNegative,
        Color,
        Notes,
        DateOnly.FromDateTime(DateTime.UtcNow),
        DateTime.UtcNow);

    // Only EF Core fills Wallet.Methods, so a test that needs them loaded adds them to the backing field
    public static void AttachPaymentMethod(Wallet wallet, PaymentMethod paymentMethod) =>
        GetMethods(wallet).Add(paymentMethod);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_methods")]
    private static extern ref List<PaymentMethod> GetMethods(Wallet wallet);
}