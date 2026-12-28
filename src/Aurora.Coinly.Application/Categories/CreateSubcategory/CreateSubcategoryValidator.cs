using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

internal sealed class CreateSubcategoryValidator : AbstractValidator<CreateSubcategoryCommand>
{
    public CreateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);

        RuleFor(x => x.BudgetType).IsInEnum();
    }
}
