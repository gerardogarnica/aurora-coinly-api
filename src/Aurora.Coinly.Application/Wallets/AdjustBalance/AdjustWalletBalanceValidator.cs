namespace Aurora.Coinly.Application.Wallets.AdjustBalance;

internal sealed class AdjustWalletBalanceValidator : AbstractValidator<AdjustWalletBalanceCommand>
{
    public AdjustWalletBalanceValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.Balance).MustBeValidSignedAmount();

        // Today is in UTC, so the person's local day can still be yesterday
        RuleFor(x => x.AdjustedOn)
            .GreaterThanOrEqualTo(_ => dateTimeService.Today.AddDays(-1))
            .LessThanOrEqualTo(_ => dateTimeService.Today);

        RuleFor(x => x.Notes).MaximumLength(WalletHistory.MaxDescriptionLength);
    }
}
