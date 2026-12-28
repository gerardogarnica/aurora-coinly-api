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

    public static readonly BaseError MonthOutOfRange = BaseError.Validation(
        "RecurringAmount.MonthOutOfRange",
        "The change must be between the starting month and the last one");

    public static readonly BaseError HasEnded = BaseError.Validation(
        "RecurringAmount.HasEnded",
        "It has already ended, so it can no longer change");

    public static readonly BaseError AlreadyStarted = BaseError.Validation(
        "RecurringAmount.AlreadyStarted",
        "It already counted in past months, so it can only be ended");
}
