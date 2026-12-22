namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

internal sealed class CreateSubcategoryValidator : AbstractValidator<CreateSubcategoryCommand>
{
    public CreateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);
    }
}
