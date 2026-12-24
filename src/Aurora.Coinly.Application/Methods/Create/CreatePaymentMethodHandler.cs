namespace Aurora.Coinly.Application.Methods.Create;

internal sealed class CreatePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreatePaymentMethodCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreatePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get wallet
        Wallet? wallet = null;
        if (command.WalletId is not null)
        {
            wallet = await dbContext
                .Wallets
                .SingleOrDefaultAsync(x => x.Id == command.WalletId.Value && x.UserId == userContext.UserId, cancellationToken);

            if (wallet is null)
            {
                return Result.Fail<Guid>(WalletErrors.NotFound);
            }
        }

        // Get billing cycle
        BillingCycle? billingCycle = null;
        if (command.StatementCutoffDay is int statementCutoffDay && command.SuggestedPaymentDay is int suggestedPaymentDay)
        {
            Result<BillingCycle> billingCycleResult = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);
            if (!billingCycleResult.IsSuccessful)
            {
                return Result.Fail<Guid>(billingCycleResult.Error);
            }

            billingCycle = billingCycleResult.Value;
        }

        // Get other payment methods: the first one a user creates is the default
        List<PaymentMethod> methods = await dbContext
            .PaymentMethods
            .Where(x => x.UserId == userContext.UserId)
            .ToListAsync(cancellationToken);

        bool isDefault = command.IsDefault || methods.Count == 0;

        // Create payment method
        Result<PaymentMethod> result = PaymentMethod.Create(
            userContext.UserId,
            command.Name,
            isDefault,
            command.Type!.Value,
            wallet,
            billingCycle,
            command.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        if (isDefault)
        {
            // Rows deleted before archiving existed can still carry the default mark
            PaymentMethod? defaultMethod = methods.Find(x => x.IsDefault && !x.IsArchived);
            defaultMethod?.SetAsNotDefault(dateTimeService.UtcNow);
        }

        dbContext.PaymentMethods.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
