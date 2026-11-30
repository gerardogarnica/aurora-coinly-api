namespace Aurora.Coinly.Application.Transactions.CreateIncome;

internal sealed class CreateIncomeTransactionCommandValidator : AbstractValidator<CreateIncomeTransactionCommand>
{
    public CreateIncomeTransactionCommandValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.Description)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Transaction.MaxDescriptionLength);

        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .LessThanOrEqualTo(dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");

        RuleFor(x => x.CurrencyCode)
            .MustBeValidCurrencyCode();

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .PrecisionScale(9, 2, true);

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);

        RuleFor(x => x.WalletId).NotEmpty();
    }
}
