using Aurora.Coinly.Application.Categories.Create;

namespace Aurora.Coinly.Application.UnitTests.Categories.Create;

public sealed class CreateCategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateCategoryHandler _handler;

    public CreateCategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new CreateCategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_CreateCategoryWithSubcategories_When_NameIsNew()
    {
        // Arrange
        _dbContext.Seed(c => c.Categories);
        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, [new("Combustible", BudgetType.Variable), new("Matrícula", BudgetType.Occasional)]);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Categories.Received(1).Add(Arg.Is<Category>(x =>
            x.Id == result.Value &&
            x.Name == "Transporte" &&
            x.Subcategories.Single(s => s.Name == "Combustible").BudgetType == BudgetType.Variable &&
            x.Subcategories.Single(s => s.Name == "Matrícula").BudgetType == BudgetType.Occasional));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_SaveNothing_When_ASubcategoryHasNoBudgetType()
    {
        // Arrange
        _dbContext.Seed(c => c.Categories);
        var command = new CreateCategoryCommand("Vehículo", TransactionType.Expense, "car", "#000000", null, [new("Combustible", BudgetType.Variable), new("Matrícula", null)]);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.BudgetTypeRequired);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNameAlreadyExistsError_When_CategoryOfSameTypeHasName()
    {
        // Arrange
        Category existing = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
        _dbContext.Seed(c => c.Categories, existing);
        var command = new CreateCategoryCommand("transporte", TransactionType.Expense, "car", "#000000", null, []);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NameAlreadyExists);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CreateCategory_When_SameNameBelongsToOtherTypeOrOtherUser()
    {
        // Arrange
        Category incomeCategory = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Income);
        Category otherUserCategory = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte");
        _dbContext.Seed(c => c.Categories, incomeCategory, otherUserCategory);
        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, []);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

[Fact]
public async Task Should_ReturnNameAlreadyExistsError_When_NameDiffersOnlyBySpaces()
{
    // Arrange
    Category existing = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
    _dbContext.Seed(c => c.Categories, existing);
    var command = new CreateCategoryCommand("  transporte  ", TransactionType.Expense, "car", "#000000", null, []);

    // Act
    Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.NameAlreadyExists);
    await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
}
}
