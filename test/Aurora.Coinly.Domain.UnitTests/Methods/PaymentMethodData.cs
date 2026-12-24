using Aurora.Coinly.Domain.UnitTests.Users;
using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

internal static class PaymentMethodData
{
    public const string Name = "Test payment method";
    public const bool IsDefault = false;
    public const string? Notes = "Notes of the payment method";
    public static readonly BillingCycle BillingCycle = BillingCycle.Create(20, 5).Value;
    public static readonly DateTime CreatedOnUtc = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public static PaymentMethod GetPaymentMethod() =>
        CreatePaymentMethod(PaymentMethodType.Credit, null, BillingCycle).Value;

    public static PaymentMethod GetImmediatePaymentMethod() =>
        GetImmediatePaymentMethod(WalletData.GetWallet());

    public static PaymentMethod GetImmediatePaymentMethod(Wallet wallet) =>
        CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null).Value;

    public static Result<PaymentMethod> CreatePaymentMethod(
        PaymentMethodType type,
        Wallet? wallet,
        BillingCycle? billingCycle,
        string name = Name) => PaymentMethod.Create(
            UserData.GetUser().Id,
            name,
            IsDefault,
            type,
            wallet,
            billingCycle,
            Notes,
            CreatedOnUtc);
}
