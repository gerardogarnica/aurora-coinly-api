namespace Aurora.Coinly.Application.Budgets;

public sealed record BudgetModel(
    Guid BudgetId,
    Guid CategoryId,
    BudgetCategoryModel Category,
    int BudgetYear,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    BudgetFrequency Frequency,
    List<BudgetPeriodModel> Periods);

public sealed record BudgetCategoryModel(
    Guid CategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color,
    bool IsArchived);

internal static class BudgetModelExtensions
{
    internal static BudgetModel ToModel(this Budget budget, IReadOnlyDictionary<Guid, string> descriptions) => new(
        budget.Id,
        budget.Category.Id,
        new BudgetCategoryModel(
            budget.Category.Id,
            budget.Category.Name,
            budget.Category.Type,
            budget.Category.Icon.Value,
            budget.Category.Color.Value,
            budget.Category.IsArchived),
        budget.Year,
        budget.Frequency,
        [.. budget.Periods.Select(x => x.ToModel(descriptions)).OrderBy(x => x.PeriodBegins)]);
}