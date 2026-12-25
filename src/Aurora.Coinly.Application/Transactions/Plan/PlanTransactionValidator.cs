namespace Aurora.Coinly.Application.Transactions.Plan;

internal sealed class PlanTransactionValidator : AbstractValidator<PlanTransactionCommand>
{
    public PlanTransactionValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Type).NotNull().IsInEnum();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Description).MustBeValidName(Transaction.MaxDescriptionLength);

        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.TransactionDate)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .WithMessage("'{PropertyName}' must be today or in the future.");

        RuleFor(x => x.CurrencyCode).MustBeValidCurrencyCode();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.Notes).MaximumLength(Transaction.MaxNotesLength);
    }
}
