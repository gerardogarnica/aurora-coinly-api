namespace Aurora.Coinly.Application.Transactions.GetById;

internal sealed class GetTransactionByIdValidator : AbstractValidator<GetTransactionByIdQuery>
{
    public GetTransactionByIdValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Today).MustBeLocalToday(dateTimeService);
    }
}
