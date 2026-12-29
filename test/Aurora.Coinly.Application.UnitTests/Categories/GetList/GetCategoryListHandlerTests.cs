using Aurora.Coinly.Application.Categories.GetList;

namespace Aurora.Coinly.Application.UnitTests.Categories.GetList;

public sealed class GetCategoryListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetCategoryListHandler _handler;

    public GetCategoryListHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _handler = new GetCategoryListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedCategoriesAndSubcategories_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedTransportAndLeisure();

        // Act
        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(null, false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategorySummaryResponse transport = result.Value.Should().ContainSingle().Subject;
        transport.Name.Should().Be("Transporte");
        transport.Subcategories.Select(x => x.Name).Should().Equal("Combustible");
    }

    [Fact]
    public async Task Should_ReturnEffectiveArchivedState_When_ArchivedAreRequested()
    {
        // Arrange
        SeedTransportAndLeisure();

        // Act
        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(null, true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().HaveCount(2);

        CategorySummaryResponse leisure = result.Value.Single(x => x.Name == "Ocio");
        leisure.IsArchived.Should().BeTrue();
        leisure.Subcategories.Should().ContainSingle(x => x.Name == "Cine" && x.IsArchived);

        CategorySummaryResponse transport = result.Value.Single(x => x.Name == "Transporte");
        transport.IsArchived.Should().BeFalse();
        transport.Subcategories.Single(x => x.Name == "Combustible").IsArchived.Should().BeFalse();
        transport.Subcategories.Single(x => x.Name == "Peajes").IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnOnlyCategoriesOfType_When_TypeIsRequested()
    {
        // Arrange
        Category transport = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        Category salary = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        _dbContext.Seed(c => c.Categories, transport, salary);

        // Act
        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(TransactionType.Income, false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Name.Should().Be("Salario");
    }

    [Fact]
    public async Task Should_ReturnBudgetTypeOnlyInExpenses_When_ThereAreBothTypes()
    {
        // Arrange
        Category studies = CategoryCommandData.GetExpenseCategory(CategoryCommandData.UserId, "Educación", BudgetType.Occasional, "Matrícula");
        Category salary = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        _dbContext.Seed(c => c.Categories, studies, salary);

        // Act
        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(null, false), CancellationToken.None);

        // Assert
        result.Value.SelectMany(x => x.Subcategories)
            .Select(x => (x.Name, x.BudgetType))
            .Should()
            .BeEquivalentTo([("Matrícula", BudgetType.Occasional), ("Sueldo", (BudgetType?)null)]);
    }

    [Fact]
    public async Task Should_ExcludeCategoriesOfOtherUsers()
    {
        // Arrange
        Category own = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        Category other = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Ocio", TransactionType.Expense, "Cine");
        _dbContext.Seed(c => c.Categories, own, other);

        // Act
        Result<IReadOnlyCollection<CategorySummaryResponse>> result = await _handler.Handle(new GetCategoryListQuery(null, true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Name.Should().Be("Transporte");
    }

    private void SeedTransportAndLeisure()
    {
        Category transport = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        transport.ArchiveSubcategory(transport.Subcategories.Single(x => x.Name == "Peajes").Id, CategoryCommandData.UtcNow);

        Category leisure = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Ocio", TransactionType.Expense, "Cine");
        leisure.Archive(CategoryCommandData.UtcNow);

        _dbContext.Seed(c => c.Categories, transport, leisure);
    }
}
