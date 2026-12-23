using Aurora.Coinly.Application.Wallets;

namespace Aurora.Coinly.Application.Methods;

public sealed record PaymentMethodModel(
    Guid PaymentMethodId,
    WalletModel? Wallet,
    string Name,
    bool IsDefault,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    PaymentMethodType Type,
    int? StatementCutoffDay,
    int? SuggestedPaymentDay,
    bool IsArchived,
    string? Notes);

internal static class PaymentMethodModelExtensions
{
    internal static PaymentMethodModel ToModel(this PaymentMethod paymentMethod) => new(
        paymentMethod.Id,
        paymentMethod.Wallet?.ToModel(),
        paymentMethod.Name,
        paymentMethod.IsDefault,
        paymentMethod.Type,
        paymentMethod.BillingCycle?.StatementCutoffDay,
        paymentMethod.BillingCycle?.SuggestedPaymentDay,
        paymentMethod.IsArchived,
        paymentMethod.Notes);
}
