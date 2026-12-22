namespace Aurora.Coinly.Application.Categories.GetList;

public sealed record GetCategoryListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<CategoryModel>>;
