namespace Aurora.Coinly.Application.Transactions.Update;

internal sealed class UpdateTransactionValidator : AbstractValidator<UpdateTransactionCommand>
{
    public UpdateTransactionValidator()
    {
        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        // Whether it can be in the past or in the future depends on the status, so the transaction checks it
        RuleFor(x => x.TransactionDate).NotEmpty();

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
