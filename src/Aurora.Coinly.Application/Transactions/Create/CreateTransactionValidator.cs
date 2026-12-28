namespace Aurora.Coinly.Application.Transactions.Create;

internal sealed class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Type).NotNull().IsInEnum();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        RuleFor(x => x.TransactionDate)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
