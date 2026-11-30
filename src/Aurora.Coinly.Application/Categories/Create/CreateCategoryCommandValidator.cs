using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Category.MaxNameLength);

        RuleFor(x => x.MaxDaysToReverse)
            .NotEmpty()
            .InclusiveBetween(0, 15);

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);
    }
}
