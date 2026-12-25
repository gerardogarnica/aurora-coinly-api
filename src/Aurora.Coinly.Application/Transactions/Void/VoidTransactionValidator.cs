namespace Aurora.Coinly.Application.Transactions.Void;

internal sealed class VoidTransactionValidator : AbstractValidator<VoidTransactionCommand>
{
    public VoidTransactionValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.VoidedOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);
    }
}
