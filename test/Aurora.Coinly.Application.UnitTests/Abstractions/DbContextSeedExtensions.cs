namespace Aurora.Coinly.Application.UnitTests.Abstractions;

internal static class DbContextSeedExtensions
{
    internal static DbSet<T> Seed<T>(
        this ICoinlyDbContext dbContext,
        Func<ICoinlyDbContext, DbSet<T>> selector,
        params IEnumerable<T> items) where T : class
    {
        DbSet<T> mockSet = MockDbSetHelper.CreateMockDbSet(items);
        selector(dbContext).Returns(mockSet);

        return mockSet;
    }
}
