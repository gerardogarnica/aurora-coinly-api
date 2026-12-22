namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

internal sealed class MoveSubcategoryValidator : AbstractValidator<MoveSubcategoryCommand>
{
    public MoveSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.TargetCategoryId).NotEmpty();
    }
}
