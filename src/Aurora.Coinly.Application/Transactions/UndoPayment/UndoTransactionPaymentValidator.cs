namespace Aurora.Coinly.Application.Transactions.UndoPayment;

internal sealed class UndoTransactionPaymentValidator : AbstractValidator<UndoTransactionPaymentCommand>
{
    public UndoTransactionPaymentValidator(IDateTimeService dateTimeService)
    {
        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.UndoneOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);
    }
}
