namespace Aurora.Coinly.Application.Budgets.GetById;

internal sealed class GetBudgetByIdValidator : AbstractValidator<GetBudgetByIdQuery>
{
    public GetBudgetByIdValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Month).MustBeNearbyMonth(dateTimeService);
    }
}
