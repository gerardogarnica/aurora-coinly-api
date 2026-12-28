using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Category.MaxNameLength);

        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);

        RuleFor(x => x.Subcategories).NotNull();

        RuleForEach(x => x.Subcategories).ChildRules(subcategory =>
        {
            subcategory.RuleFor(x => x.Name).MustBeValidName(Subcategory.MaxNameLength);

            subcategory.RuleFor(x => x.BudgetType).IsInEnum();
        });

        RuleFor(x => x.Subcategories)
            .Must(x => x.Select(subcategory => subcategory.Name?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
            .When(x => x.Subcategories is not null)
            .WithMessage("'{PropertyName}' cannot contain repeated names.");
    }
}
