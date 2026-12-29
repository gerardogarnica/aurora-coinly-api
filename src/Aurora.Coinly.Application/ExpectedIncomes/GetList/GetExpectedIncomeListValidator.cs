namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

internal sealed class GetExpectedIncomeListValidator : AbstractValidator<GetExpectedIncomeListQuery>
{
    public GetExpectedIncomeListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
