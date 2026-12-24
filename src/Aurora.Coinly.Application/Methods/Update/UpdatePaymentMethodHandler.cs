namespace Aurora.Coinly.Application.Methods.Update;

internal sealed class UpdatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdatePaymentMethodCommand>
{
    public async Task<Result> Handle(
        UpdatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Get wallet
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

        // Get billing cycle
        BillingCycle? billingCycle = null;
        if (command.StatementCutoffDay is int statementCutoffDay && command.SuggestedPaymentDay is int suggestedPaymentDay)
        {
            Result<BillingCycle> billingCycleResult = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);
            if (!billingCycleResult.IsSuccessful)
            {
                return Result.Fail(billingCycleResult.Error);
            }

            billingCycle = billingCycleResult.Value;
        }

        // Update payment method
        Result<PaymentMethod> result = paymentMethod.Update(
            command.Name,
            wallet,
            billingCycle,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
