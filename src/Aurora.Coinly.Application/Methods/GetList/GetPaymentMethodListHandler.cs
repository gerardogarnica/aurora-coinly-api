namespace Aurora.Coinly.Application.Methods.GetList;

internal sealed class GetPaymentMethodListHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext) : IQueryHandler<GetPaymentMethodListQuery, IReadOnlyCollection<PaymentMethodSummaryResponse>>
{
    public async Task<Result<IReadOnlyCollection<PaymentMethodSummaryResponse>>> Handle(
        GetPaymentMethodListQuery query,
        CancellationToken cancellationToken)
    {
        // Get payment methods
        IQueryable<PaymentMethod> methodsQuery = dbContext
            .PaymentMethods
            .Include(x => x.Wallet)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking();

        if (!query.ShowArchived)
        {
            methodsQuery = methodsQuery.Where(x => !x.IsArchived);
        }

        List<PaymentMethod> methods = await methodsQuery
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        // Return payment method summaries
        return methods.Select(ToResponse).ToList();
    }

    private static PaymentMethodSummaryResponse ToResponse(PaymentMethod paymentMethod) => new(
        paymentMethod.Id,
        paymentMethod.Name,
        paymentMethod.Type,
        paymentMethod.IsDefault,
        ToWalletResponse(paymentMethod.Wallet),
        paymentMethod.BillingCycle?.StatementCutoffDay,
        paymentMethod.BillingCycle?.SuggestedPaymentDay,
        paymentMethod.IsArchived,
        paymentMethod.Notes);

    private static PaymentMethodWalletSummaryResponse? ToWalletResponse(Wallet? wallet) => wallet is null
        ? null
        : new PaymentMethodWalletSummaryResponse(
            wallet.Id,
            wallet.Name,
            wallet.Type,
            wallet.Icon,
            wallet.Color,
            wallet.Balance.Currency.Code);
}
