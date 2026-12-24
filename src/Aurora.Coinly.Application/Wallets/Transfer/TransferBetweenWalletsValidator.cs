namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsValidator : AbstractValidator<TransferBetweenWalletsCommand>
{
    public TransferBetweenWalletsValidator(IDateTimeService dateTimeService)
    {
        RuleFor(x => x.SourceWalletId).NotEmpty();

        RuleFor(x => x.DestinationWalletId).NotEmpty();

        RuleFor(x => x.Amount).MustBePositiveAmount();

        RuleFor(x => x.TransferredOn)
            .NotEmpty()
            .LessThanOrEqualTo(_ => dateTimeService.Today)
            .WithMessage("'{PropertyName}' must be today or in the past.");
    }
}
