using Aurora.Coinly.Domain.Transactions;
using Aurora.Coinly.Domain.Users;
using Aurora.Coinly.Domain.Wallets;
using Aurora.Coinly.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace Aurora.Coinly.ArchitectureTests;

public class InfrastructureLayerTests : BaseTest
{
    private const string ConcurrencyTokenColumn = "xmin";

    public static TheoryData<Type> ConcurrencyProtectedEntities =>
    [
        typeof(Transaction),
        typeof(User),
        typeof(UserToken),
        typeof(Wallet)
    ];

    // Without the token two simultaneous operations overwrite each other, and no other test notices.
    [Theory]
    [MemberData(nameof(ConcurrencyProtectedEntities))]
    public void Entity_Should_HaveConcurrencyToken(Type entity)
    {
        // Building the model doesn't open a connection.
        DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql()
            .Options;

        using var dbContext = new ApplicationDbContext(options);

        IEntityType? entityType = dbContext.Model.FindEntityType(entity);

        entityType.ShouldNotBeNull();
        entityType
            .GetProperties()
            .Where(property => property.IsConcurrencyToken)
            .Select(property => property.GetColumnName())
            .ShouldBe([ConcurrencyTokenColumn]);
    }
}
