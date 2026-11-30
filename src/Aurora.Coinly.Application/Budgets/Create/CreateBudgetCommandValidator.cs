namespace Aurora.Coinly.Application.Budgets.Create;

internal sealed class CreateBudgetCommandValidator : AbstractValidator<CreateBudgetCommand>
{
    public CreateBudgetCommandValidator(IDateTimeService dateTimeService)
    {
        int currentYear = dateTimeService.Today.Year;

        RuleFor(x => x.Year)
            .InclusiveBetween(currentYear, currentYear + 1)
            .WithMessage("'{PropertyName}' must be between {From} and {To}.");

        RuleFor(x => x.CurrencyCode)
            .MustBeValidCurrencyCode();

        RuleFor(x => x.AmountLimit)
            .GreaterThanOrEqualTo(0)
            .PrecisionScale(9, 2, true);
    }
}
