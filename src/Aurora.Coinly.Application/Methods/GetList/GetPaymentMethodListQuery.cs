namespace Aurora.Coinly.Application.Methods.GetList;

public sealed record GetPaymentMethodListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<PaymentMethodSummaryResponse>>;
