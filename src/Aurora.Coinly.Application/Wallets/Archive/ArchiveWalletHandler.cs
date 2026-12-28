namespace Aurora.Coinly.Application.Wallets.Archive;

internal sealed class ArchiveWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveWalletCommand>
{
    public async Task<Result> Handle(
        ArchiveWalletCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet with its methods: an active one prevents archiving it
        Wallet? wallet = await dbContext
            .Wallets
            .Include(x => x.Methods)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        // Archive wallet
        Result<Wallet> result = wallet.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // It no longer admits contributions: this month is the last one
        await dbContext.SavingsContributions.EndAsync(
            x => x.UserId == userContext.UserId && x.WalletId == command.Id,
            dateTimeService.Today,
            dateTimeService.UtcNow,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
