using System.Linq.Expressions;

namespace Aurora.Coinly.Application.Abstractions.Data;

internal static class RecurringAmountExtensions
{
    // The ones with some month within the range
    internal static IQueryable<TEntity> InForceIn<TEntity>(
        this IQueryable<TEntity> amounts,
        DateRange dateRange) where TEntity : RecurringAmount =>
        amounts.Where(x => x.StartMonth <= dateRange.End && (x.LastMonth == null || x.LastMonth >= dateRange.Start));

    // What they are for was archived or changed, so they end in the same save. The ones left with no month are deleted
    internal static async Task EndAsync<TEntity>(
        this DbSet<TEntity> amounts,
        Expression<Func<TEntity, bool>> isAffected,
        DateOnly lastMonth,
        DateTime updatedOnUtc,
        CancellationToken cancellationToken) where TEntity : RecurringAmount
    {
        List<TEntity> affected = await amounts
            .Where(isAffected)
            .ToListAsync(cancellationToken);

        foreach (TEntity amount in affected.Where(x => !x.EndBy(lastMonth, updatedOnUtc)))
        {
            amounts.Remove(amount);
        }
    }
}
