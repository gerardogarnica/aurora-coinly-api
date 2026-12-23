using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.Update;

internal sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name).MustBeValidName(Category.MaxNameLength);

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);
    }
}
