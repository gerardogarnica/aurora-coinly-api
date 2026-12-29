namespace Aurora.Coinly.Application.Wallets.Update;

internal sealed class UpdateWalletHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateWalletCommand>
{
    public async Task<Result> Handle(
        UpdateWalletCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = await dbContext
            .Wallets
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (wallet is null)
        {
            return Result.Fail(WalletErrors.NotFound);
        }

        Result<Icon> icon = Icon.Create(command.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail(icon.Error);
        }

        Result<Color> color = Color.Create(command.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail(color.Error);
        }

        SavingsPurpose? previousPurpose = wallet.Purpose;

        // Update wallet
        Result<Wallet> result = wallet.Update(
            command.Name,
            command.Purpose,
            command.AllowNegative,
            icon.Value,
            color.Value,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        // What goes to it now comes from the annual goals, so its contribution ends in the previous month
        if (wallet.Purpose is SavingsPurpose.OccasionalExpenses && previousPurpose is not SavingsPurpose.OccasionalExpenses)
        {
            await dbContext.SavingsContributions.EndAsync(
                x => x.UserId == userContext.UserId && x.WalletId == command.Id,
                dateTimeService.Today.AddMonths(-1),
                dateTimeService.UtcNow,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
