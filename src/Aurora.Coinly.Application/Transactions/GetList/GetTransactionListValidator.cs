namespace Aurora.Coinly.Application.Transactions.GetList;

internal sealed class GetTransactionListValidator : AbstractValidator<GetTransactionListQuery>
{
    public GetTransactionListValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
    }
}
