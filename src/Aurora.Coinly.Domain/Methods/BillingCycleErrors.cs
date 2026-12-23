namespace Aurora.Coinly.Domain.Methods;

public static class BillingCycleErrors
{
    public static readonly BaseError InvalidStatementCutoffDay = BaseError.Validation(
        "BillingCycle.InvalidStatementCutoffDay",
        $"The statement cutoff day must be between {BillingCycle.MinDay} and {BillingCycle.MaxDay}");

    public static readonly BaseError InvalidSuggestedPaymentDay = BaseError.Validation(
        "BillingCycle.InvalidSuggestedPaymentDay",
        $"The suggested payment day must be between {BillingCycle.MinDay} and {BillingCycle.MaxDay}");
}
