namespace Aurora.Coinly.Application.Budgets.Create;

internal sealed class CreateBudgetValidator : AbstractValidator<CreateBudgetCommand>
{
    public CreateBudgetValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
