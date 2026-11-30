namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsValidator : AbstractValidator<TransferBetweenWalletsCommand>
{
    public TransferBetweenWalletsValidator()
    {
        RuleFor(x => x.Amount)
            .MustBePositiveAmount();
    }
}
