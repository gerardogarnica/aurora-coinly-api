namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryValidator : AbstractValidator<UpdateSubcategoryCommand>
{
    public UpdateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);
    }
}
