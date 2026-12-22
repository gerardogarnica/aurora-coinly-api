using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Category.MaxNameLength);

        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);

        RuleFor(x => x.Subcategories).NotNull();

        RuleForEach(x => x.Subcategories)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);

        RuleFor(x => x.Subcategories)
            .Must(x => x.Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
            .When(x => x.Subcategories is not null)
            .WithMessage("'{PropertyName}' cannot contain repeated names.");
    }
}
