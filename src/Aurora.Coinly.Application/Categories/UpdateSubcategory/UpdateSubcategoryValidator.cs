using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryValidator : AbstractValidator<UpdateSubcategoryCommand>
{
    public UpdateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);

        RuleFor(x => x.BudgetType).IsInEnum();
    }
}
