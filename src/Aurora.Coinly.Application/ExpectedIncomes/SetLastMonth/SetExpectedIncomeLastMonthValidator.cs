namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

internal sealed class SetExpectedIncomeLastMonthValidator : AbstractValidator<SetExpectedIncomeLastMonthCommand>
{
    public SetExpectedIncomeLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
