namespace Aurora.Coinly.Application.Transactions.Process;

internal sealed class ProcessTransactionPaymentValidator : AbstractValidator<ProcessTransactionPaymentCommand>
{
    public ProcessTransactionPaymentValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.PaymentDate)
            .NotEmpty()
            .LessThanOrEqualTo(dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");
    }
}
