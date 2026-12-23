using Aurora.Coinly.Application.Categories.MoveSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.MoveSubcategory;

public sealed class MoveSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly MoveSubcategoryHandler _handler;

    public MoveSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new MoveSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveSubcategory_When_TargetCategoryIsValid()
    {
        // Arrange
        Category source = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category target = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = source.Subcategories.Single(x => x.Name == "Peajes");
        _dbContext.Seed(c => c.Categories, source, target);

        // Act
        Result result = await _handler.Handle(new MoveSubcategoryCommand(source.Id, tolls.Id, target.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        target.Subcategories.Should().Contain(tolls);
        source.Subcategories.Should().NotContain(tolls);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TargetCategoryBelongsToOtherUser()
    {
        // Arrange
        Category source = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category target = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = source.Subcategories.Single(x => x.Name == "Peajes");
        _dbContext.Seed(c => c.Categories, source, target);

        // Act
        Result result = await _handler.Handle(new MoveSubcategoryCommand(source.Id, tolls.Id, target.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        source.Subcategories.Should().Contain(tolls);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
