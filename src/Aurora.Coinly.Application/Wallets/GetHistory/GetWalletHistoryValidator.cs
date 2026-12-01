namespace Aurora.Coinly.Application.Wallets.GetHistory;

internal sealed class GetWalletHistoryValidator : AbstractValidator<GetWalletHistoryQuery>
{
    public GetWalletHistoryValidator()
    {
        RuleFor(x => x.DateTo)
            .GreaterThanOrEqualTo(x => x.DateFrom);
    }
}
