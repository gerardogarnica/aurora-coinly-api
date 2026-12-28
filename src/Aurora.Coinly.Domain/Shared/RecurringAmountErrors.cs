namespace Aurora.Coinly.Domain.Shared;

public static class RecurringAmountErrors
{
    public static readonly BaseError InvalidAmount = BaseError.Validation(
        "RecurringAmount.InvalidAmount",
        "The amount must be greater than zero");

    public static readonly BaseError MonthInPast = BaseError.Validation(
        "RecurringAmount.MonthInPast",
        "The month has already passed");

    public static readonly BaseError LastMonthBeforeStart = BaseError.Validation(
        "RecurringAmount.LastMonthBeforeStart",
        "The last month must be the starting month or a later one");
}
