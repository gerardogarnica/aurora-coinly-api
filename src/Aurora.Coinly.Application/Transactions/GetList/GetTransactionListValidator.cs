namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListValidator : AbstractValidator<GetTransactionListQuery>
{
    public GetTransactionListValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can be yesterday or tomorrow
        RuleFor(x => x.Today)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
    }
}
