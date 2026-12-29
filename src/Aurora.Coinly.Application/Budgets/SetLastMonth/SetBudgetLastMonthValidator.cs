namespace Aurora.Coinly.Application.Budgets.SetLastMonth;

internal sealed class SetBudgetLastMonthValidator : AbstractValidator<SetBudgetLastMonthCommand>
{
    public SetBudgetLastMonthValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.LastMonth).MustBeNearbyMonth(dateTimeService);
    }
}
