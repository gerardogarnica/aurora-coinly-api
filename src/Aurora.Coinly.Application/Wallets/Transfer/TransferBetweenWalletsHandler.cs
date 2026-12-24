namespace Aurora.Coinly.Application.Wallets.Transfer;

internal sealed class TransferBetweenWalletsHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<TransferBetweenWalletsCommand>
{
    public async Task<Result> Handle(
        TransferBetweenWalletsCommand command,
        CancellationToken cancellationToken)
    {
        // Get source wallet
        Wallet? sourceWallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.SourceWalletId && x.UserId == userContext.UserId, cancellationToken);

        if (sourceWallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Get destination wallet
        Wallet? destinationWallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.DestinationWalletId && x.UserId == userContext.UserId, cancellationToken);

        if (destinationWallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Transfer the money
        Result<Wallet> result = sourceWallet.TransferTo(
            destinationWallet,
            new Money(command.Amount, sourceWallet.Balance.Currency),
            command.TransferredOn,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
