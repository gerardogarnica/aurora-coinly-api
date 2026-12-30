namespace Aurora.Coinly.Application.Abstractions.Data;

public static class ConcurrencyErrors
{
    public static readonly BaseError ConcurrentUpdate = BaseError.Conflict(
        "Concurrency.ConcurrentUpdate",
        "The data was modified by another request. Reload it and try again.");
}
