namespace Aurora.Coinly.Application.SavingsContributions.Create;

internal sealed class CreateSavingsContributionHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateSavingsContributionCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSavingsContributionCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.WalletId && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail<Guid>(WalletErrors.NotFound);
        }

        // Create contribution
        Result<SavingsContribution> result = SavingsContribution.Create(
            userContext.UserId,
            wallet,
            command.Amount,
            command.StartMonth,
            command.LastMonth,
            dateTimeService.Today,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        // Check that the wallet has no other contribution in those months
        List<SavingsContribution> contributions = await dbContext
            .SavingsContributions
            .AsNoTracking()
            .Where(x => x.WalletId == command.WalletId && x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        if (contributions.Exists(x => x.Overlaps(command.StartMonth, command.LastMonth)))
        {
            return Result.Fail<Guid>(SavingsContributionErrors.AlreadyExists);
        }

        dbContext.SavingsContributions.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
