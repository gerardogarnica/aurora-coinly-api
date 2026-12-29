using Aurora.Coinly.Application.Categories.CreateSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.CreateSubcategory;

public sealed class CreateSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateSubcategoryHandler _handler;

    public CreateSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new CreateSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddSubcategoryWithItsBudgetType_When_CategoryIsOwn()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Vehículo");
        _dbContext.Seed(c => c.Categories, category);
        var command = new CreateSubcategoryCommand(category.Id, "Matrícula", BudgetType.Occasional);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.Subcategories.Should().ContainSingle(x => x.Id == result.Value && x.BudgetType == BudgetType.Occasional);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Vehículo");
        _dbContext.Seed(c => c.Categories, category);
        var command = new CreateSubcategoryCommand(category.Id, "Matrícula", BudgetType.Occasional);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        category.Subcategories.Should().BeEmpty();
    }
}
