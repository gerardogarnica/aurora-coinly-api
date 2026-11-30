using Aurora.Coinly.Application.Abstractions.Validations;

namespace Aurora.Coinly.Application.Categories.Update;

internal sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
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
