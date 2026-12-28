namespace Aurora.Coinly.Application.UnitTests.SavingsContributions;

internal static class SavingsContributionCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);

    public static DateOnly Month(int month, int year = 2026) => new(year, month, 1);

    // A savings wallet, or a daily one when it has no purpose
    public static Wallet GetWallet(
        Guid userId,
        SavingsPurpose? purpose = SavingsPurpose.EmergencyFund,
        string name = "Emergencia",
        decimal initialBalance = 0m,
        string currencyCode = "USD") => Wallet.Create(
            userId,
            name,
            new Money(initialBalance, Currency.FromCode(currencyCode)),
            purpose is null ? WalletType.Daily : WalletType.Savings,
            purpose,
            false,
            Icon.Create("piggy-bank").Value,
            Color.Create("#1E88E5").Value,
            null,
            Month(1),
            UtcNow).Value;

    // Created in its own first month, so it can start before today
    public static SavingsContribution GetContribution(
        Wallet wallet,
        decimal amount = 400m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null)
    {
        DateOnly start = startMonth ?? Month(3);

        return SavingsContribution.Create(wallet.UserId, wallet, amount, start, lastMonth, start, UtcNow).Value;
    }
}
