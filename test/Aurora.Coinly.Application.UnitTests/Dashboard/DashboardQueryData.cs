namespace Aurora.Coinly.Application.UnitTests.Dashboard;

internal static class DashboardQueryData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2027, 3, 10, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2027, 3, 10);
    public const string IconValue = "landmark";
    public const string ColorValue = "#1E88E5";

    // A daily wallet can go below zero here
    public static Wallet GetWallet(
        string name,
        decimal balance,
        string currencyCode = "USD",
        SavingsPurpose? purpose = null,
        Guid? userId = null) => Wallet.Create(
            userId ?? UserId,
            name,
            new Money(balance, Currency.FromCode(currencyCode)),
            purpose is null ? WalletType.Daily : WalletType.Savings,
            purpose,
            purpose is null,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            new DateOnly(2025, 1, 1),
            UtcNow).Value;

    // What is bought until the 19th is due on the 25th of the same month
    public static PaymentMethod GetCard(string name, Guid? userId = null) => PaymentMethod.Create(
        userId ?? UserId,
        name,
        false,
        PaymentMethodType.Credit,
        null,
        BillingCycle.Create(20, 25).Value,
        null,
        UtcNow).Value;

    public static PaymentMethod GetCashMethod(Wallet wallet) => PaymentMethod.Create(
        wallet.UserId,
        "Efectivo",
        false,
        PaymentMethodType.Immediate,
        wallet,
        null,
        null,
        UtcNow).Value;

    public static Category GetCategory(
        string name,
        TransactionType type = TransactionType.Expense,
        Guid? userId = null,
        string subcategoryName = "General") => Category.Create(
            userId ?? UserId,
            name,
            type,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            [(subcategoryName, type is TransactionType.Expense ? BudgetType.Variable : null)],
            UtcNow).Value;

    public static Transaction GetExpense(
        Category category,
        PaymentMethod paymentMethod,
        decimal amount,
        DateOnly date,
        string currencyCode = "USD") => Transaction.Create(
            category.UserId,
            TransactionType.Expense,
            "Compra",
            category.Subcategories.First(),
            date,
            new Money(amount, Currency.FromCode(currencyCode)),
            paymentMethod,
            null,
            null,
            UtcNow).Value;

    public static Transaction GetIncome(
        Category category,
        Wallet wallet,
        decimal amount,
        DateOnly date) => Transaction.Create(
            category.UserId,
            TransactionType.Income,
            "Sueldo",
            category.Subcategories.First(),
            date,
            new Money(amount, wallet.Balance.Currency),
            null,
            wallet,
            null,
            UtcNow).Value;

    public static Transaction GetPlanned(
        Category category,
        string description,
        decimal amount,
        DateOnly date,
        PaymentMethod? paymentMethod = null) => Transaction.Plan(
            category.UserId,
            category.Type,
            description,
            category.Subcategories.First(),
            date,
            new Money(amount, Currency.Usd),
            paymentMethod,
            null,
            null,
            UtcNow).Value;
}
