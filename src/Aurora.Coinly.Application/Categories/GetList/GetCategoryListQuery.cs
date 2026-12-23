namespace Aurora.Coinly.Application.Categories.GetList;

public sealed record GetCategoryListQuery(
    TransactionType? Type,
    bool ShowArchived) : IQuery<IReadOnlyCollection<CategorySummaryResponse>>;
