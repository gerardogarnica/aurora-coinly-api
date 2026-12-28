using Aurora.Coinly.Application.Categories.LoadCatalog;

namespace Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog;

public sealed class LoadCategoryCatalogHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly LoadCategoryCatalogHandler _handler;

    public LoadCategoryCatalogHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new LoadCategoryCatalogHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddEveryCatalogCategory_When_UserHasNoCategories()
    {
        // Arrange
        List<Category> added = SeedAndCaptureAdded();

        // Act
        Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        added.Should().HaveCount(16);
        added.Should().OnlyContain(x =>
            x.UserId == CategoryCommandData.UserId &&
            !x.IsArchived &&
            x.Notes == null &&
            x.CreatedOnUtc == CategoryCommandData.UtcNow);
        added.Select(x => (x.Name, x.Type, Icon: x.Icon.Value, Color: x.Color.Value))
            .Should()
            .Equal(StarterCategoryCatalog.Categories.Select(x => (x.Name, x.Type, x.Icon, x.Color)));

        foreach ((Category category, StarterCategoryCatalog.CatalogCategory entry) in added.Zip(StarterCategoryCatalog.Categories))
        {
            category.Subcategories.Select(x => (x.Name, x.BudgetType))
                .Should()
                .Equal(entry.Subcategories.Select(x => (x.Name, x.BudgetType)));
            category.Subcategories.Should().OnlyContain(x => !x.IsArchived);
        }

        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasActiveCategory()
    {
        // Arrange
        Category existing = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
        List<Category> added = SeedAndCaptureAdded(existing);

        // Act
        Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.CatalogRequiresNoCategories);
        added.Should().BeEmpty();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasOnlyArchivedCategories()
    {
        // Arrange
        Category archived = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
        archived.Archive(CategoryCommandData.UtcNow);
        List<Category> added = SeedAndCaptureAdded(archived);

        // Act
        Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.CatalogRequiresNoCategories);
        added.Should().BeEmpty();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_LoadCatalog_When_OnlyOtherUsersHaveCategories()
    {
        // Arrange
        Category otherUserCategory = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte");
        List<Category> added = SeedAndCaptureAdded(otherUserCategory);

        // Act
        Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        added.Should().HaveCount(16);
        added.Should().OnlyContain(x => x.UserId == CategoryCommandData.UserId);
    }

    [Fact]
    public async Task Should_LoadOriginalCatalog_When_AnotherUserChangedTheirs()
    {
        // Arrange: the first user loads the catalog, renames "Otros" and archives it
        List<Category> addedForFirstUser = SeedAndCaptureAdded();
        await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        Category changed = addedForFirstUser.Single(x => x.Name == "Otros");
        changed.Update("Varios", changed.Icon, changed.Color, null, CategoryCommandData.UtcNow).IsSuccessful.Should().BeTrue();
        changed.Archive(CategoryCommandData.UtcNow).IsSuccessful.Should().BeTrue();

        _userContext.UserId.Returns(CategoryCommandData.OtherUserId);
        List<Category> addedForSecondUser = SeedAndCaptureAdded([.. addedForFirstUser]);

        // Act
        Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        addedForSecondUser.Select(x => x.Name)
            .Should()
            .Equal(StarterCategoryCatalog.Categories.Select(x => x.Name));
        addedForSecondUser.Should().OnlyContain(x => x.UserId == CategoryCommandData.OtherUserId && !x.IsArchived);
        addedForSecondUser.Select(x => x.Id).Should().NotIntersectWith(addedForFirstUser.Select(x => x.Id));
    }

    // Backs Categories with the given rows and collects what the handler passes to AddRange
    private List<Category> SeedAndCaptureAdded(params Category[] existing)
    {
        List<Category> added = [];
        DbSet<Category> categories = _dbContext.Seed(c => c.Categories, existing);
        categories
            .When(x => x.AddRange(Arg.Any<IEnumerable<Category>>()))
            .Do(call => added.AddRange(call.Arg<IEnumerable<Category>>()));

        return added;
    }
}
