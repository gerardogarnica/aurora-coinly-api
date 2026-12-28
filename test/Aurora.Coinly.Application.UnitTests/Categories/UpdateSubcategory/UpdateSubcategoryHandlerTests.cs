using Aurora.Coinly.Application.Categories.UpdateSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.UpdateSubcategory;

public sealed class UpdateSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly UpdateSubcategoryHandler _handler;

    public UpdateSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new UpdateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeNameAndBudgetType_When_CategoryIsOwn()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Variable);

        // Act
        Result result = await Update(subcategory, "Revisiones", BudgetType.Occasional);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.Name.Should().Be("Revisiones");
        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.OtherUserId, BudgetType.Variable);

        // Act
        Result result = await Update(subcategory, subcategory.Name, BudgetType.Occasional);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        subcategory.BudgetType.Should().Be(BudgetType.Variable);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Subcategory SeedSubcategory(Guid userId, BudgetType budgetType)
    {
        Category category = CategoryCommandData.GetExpenseCategory(userId, "Vehículo", budgetType, "Mantenimiento");
        _dbContext.Seed(c => c.Categories, category);

        return category.Subcategories.Single();
    }

    private Task<Result> Update(Subcategory subcategory, string name, BudgetType? budgetType) => _handler.Handle(
        new UpdateSubcategoryCommand(subcategory.CategoryId, subcategory.Id, name, budgetType),
        CancellationToken.None);
}
