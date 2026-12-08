namespace Aurora.Coinly.Infrastructure.Database;

internal static class MoneyColumnExtensions
{
    // Same text the configurations wrote by hand ("numeric(9, 2)"), so the model snapshot does not change.
    private static readonly string MoneyColumnType =
        string.Create(CultureInfo.InvariantCulture, $"numeric({Money.Precision}, {Money.Scale})");

    internal static PropertyBuilder<decimal> HasMoneyColumnType(this PropertyBuilder<decimal> builder) =>
        builder.HasColumnType(MoneyColumnType);
}
