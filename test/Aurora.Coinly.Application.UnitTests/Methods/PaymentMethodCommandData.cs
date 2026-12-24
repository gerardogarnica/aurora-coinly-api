namespace Aurora.Coinly.Application.UnitTests.Methods;

internal static class PaymentMethodCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const int StatementCutoffDay = 20;
    public const int SuggestedPaymentDay = 5;

    public static Wallet GetWallet(
        Guid userId,
        decimal initialBalance = 100m,
        string currencyCode = "USD") => Wallet.Create(
            userId,
            "Banco",
            new Money(initialBalance, Currency.FromCode(currencyCode)),
            WalletType.Daily,
            null,
            false,
            Icon.Create("landmark").Value,
            Color.Create("#000000").Value,
            null,
            Today,
            UtcNow).Value;

    public static PaymentMethod GetImmediateMethod(Wallet wallet, bool isDefault = false) => PaymentMethod.Create(
        wallet.UserId,
        "Débito",
        isDefault,
        PaymentMethodType.Immediate,
        wallet,
        null,
        null,
        UtcNow).Value;

    public static PaymentMethod GetCreditMethod(Guid userId, bool isDefault = false) => PaymentMethod.Create(
        userId,
        "Visa",
        isDefault,
        PaymentMethodType.Credit,
        null,
        BillingCycle.Create(StatementCutoffDay, SuggestedPaymentDay).Value,
        null,
        UtcNow).Value;
}
