namespace Aurora.Coinly.Application.Budgets.GetList;

internal sealed class GetBudgetListValidator : AbstractValidator<GetBudgetListQuery>
{
    public GetBudgetListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
