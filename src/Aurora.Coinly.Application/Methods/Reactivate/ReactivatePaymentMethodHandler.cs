namespace Aurora.Coinly.Application.Methods.Reactivate;

internal sealed class ReactivatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivatePaymentMethodCommand>
{
    public async Task<Result> Handle(
        ReactivatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method with its wallet, which may have been deleted since
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Get the new wallet
        Wallet? wallet = null;
        if (command.WalletId is not null)
        {
            wallet = await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == command.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail(WalletErrors.NotFound);
            }
        }

        // Reactivate payment method
        Result<PaymentMethod> result = paymentMethod.Reactivate(wallet, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
