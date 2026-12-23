namespace Aurora.Coinly.Application.Transactions.CreateExpense;

internal sealed class CreateExpenseTransactionValidator : AbstractValidator<CreateExpenseTransactionCommand>
{
    public CreateExpenseTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.PaymentMethodId).NotEmpty();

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
            .MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);

        RuleFor(x => x.WalletId)
            .NotNull()
            .When(x => x.MakePayment);
    }
}
