namespace Aurora.Coinly.Application.UnitTests.Wallets;

internal static class WalletCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string IconValue = "landmark";
    public const string ColorValue = "#1E88E5";

    public static Wallet GetDailyWallet(Guid userId, decimal initialBalance = 100m, string name = "Banco") =>
        GetWallet(userId, name, WalletType.Daily, null, initialBalance);

    public static Wallet GetSavingsWallet(Guid userId, decimal initialBalance = 100m, string name = "Emergencia") =>
        GetWallet(userId, name, WalletType.Savings, SavingsPurpose.EmergencyFund, initialBalance);

    private static Wallet GetWallet(
        Guid userId,
        string name,
        WalletType type,
        SavingsPurpose? purpose,
        decimal initialBalance) => Wallet.Create(
            userId,
            name,
            new Money(initialBalance, Currency.Usd),
            type,
            purpose,
            false,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            new DateOnly(2026, 3, 1),
            UtcNow).Value;
}
