namespace Aurora.Coinly.Application.UnitTests.Categories;

internal static class CategoryCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string IconValue = "car";
    public const string ColorValue = "#000000";

    public static Category GetCategory(
        Guid userId,
        string name,
        TransactionType type = TransactionType.Expense,
        params string[] subcategoryNames) => Category.Create(
            userId,
            name,
            type,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            subcategoryNames,
            UtcNow).Value;
}
