namespace Aurora.Coinly.Application.Transactions.Confirm;

internal sealed class ConfirmTransactionValidator : AbstractValidator<ConfirmTransactionCommand>
{
    public ConfirmTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");

        RuleFor(x => x.Amount).MustBePositiveAmount();
    }
}
