using Aurora.Coinly.Application.Categories.GetById;

namespace Aurora.Coinly.Application.UnitTests.Categories.GetById;

public sealed class GetCategoryByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetCategoryByIdHandler _handler;

    public GetCategoryByIdHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _handler = new GetCategoryByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnCategoryWithAllSubcategoriesOrderedByName_When_CategoryBelongsToUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Peajes", "Combustible");
        category.ArchiveSubcategory(category.Subcategories.Single(x => x.Name == "Peajes").Id, CategoryCommandData.UtcNow);
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result<CategoryResponse> result = await _handler.Handle(new GetCategoryByIdQuery(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.CategoryId.Should().Be(category.Id);
        result.Value.Name.Should().Be("Transporte");
        result.Value.Type.Should().Be(TransactionType.Expense);
        result.Value.Icon.Should().Be(CategoryCommandData.IconValue);
        result.Value.Color.Should().Be(CategoryCommandData.ColorValue);
        result.Value.IsArchived.Should().BeFalse();
        result.Value.Subcategories.Select(x => (x.Name, x.IsArchived)).Should().Equal(("Combustible", false), ("Peajes", true));
        result.Value.Subcategories.Should().OnlyContain(x => x.BudgetType == BudgetType.Variable);
    }

    [Fact]
    public async Task Should_MarkSubcategoriesArchived_When_CategoryIsArchived()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Ocio", TransactionType.Expense, "Cine");
        category.Archive(CategoryCommandData.UtcNow);
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result<CategoryResponse> result = await _handler.Handle(new GetCategoryByIdQuery(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.IsArchived.Should().BeTrue();
        result.Value.Subcategories.Should().ContainSingle().Which.IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte");
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result<CategoryResponse> result = await _handler.Handle(new GetCategoryByIdQuery(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryDoesNotExist()
    {
        // Arrange
        _dbContext.Seed(c => c.Categories);

        // Act
        Result<CategoryResponse> result = await _handler.Handle(new GetCategoryByIdQuery(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
    }
}
