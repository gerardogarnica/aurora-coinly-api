namespace Aurora.Coinly.Application.Transactions.GetById;

internal sealed class GetTransactionByIdValidator : AbstractValidator<GetTransactionByIdQuery>
{
    public GetTransactionByIdValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can be yesterday or tomorrow
        RuleFor(x => x.Today)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today.AddDays(1));
    }
}
