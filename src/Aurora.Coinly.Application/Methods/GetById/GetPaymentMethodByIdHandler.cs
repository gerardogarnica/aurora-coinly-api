namespace Aurora.Coinly.Application.Methods.GetById;

internal sealed class GetPaymentMethodByIdHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetPaymentMethodByIdQuery, PaymentMethodResponse>
{
    public async Task<Result<PaymentMethodResponse>> Handle(
        GetPaymentMethodByIdQuery query,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail<PaymentMethodResponse>(PaymentMethodErrors.NotFound);
        }

        // Return payment method response
        return new PaymentMethodResponse(
            paymentMethod.Id,
            paymentMethod.Name,
            paymentMethod.Type,
            paymentMethod.IsDefault,
            ToWalletResponse(paymentMethod.Wallet),
            paymentMethod.BillingCycle?.StatementCutoffDay,
            paymentMethod.BillingCycle?.SuggestedPaymentDay,
            paymentMethod.IsArchived,
            paymentMethod.Notes);
    }

    private static PaymentMethodWalletResponse? ToWalletResponse(Wallet? wallet) => wallet is null
        ? null
        : new PaymentMethodWalletResponse(
            wallet.Id,
            wallet.Name,
            wallet.Type,
            wallet.Icon,
            wallet.Color,
            wallet.Balance.Currency.Code);
}
