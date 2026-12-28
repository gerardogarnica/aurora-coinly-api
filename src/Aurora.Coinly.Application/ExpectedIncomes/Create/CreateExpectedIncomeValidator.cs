namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

internal sealed class CreateExpectedIncomeValidator : AbstractValidator<CreateExpectedIncomeCommand>
{
    public CreateExpectedIncomeValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.StartMonth).MustBeNearbyMonth(dateTimeService);

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
