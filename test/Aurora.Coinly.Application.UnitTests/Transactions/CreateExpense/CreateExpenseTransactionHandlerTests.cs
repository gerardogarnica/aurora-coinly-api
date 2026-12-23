using Aurora.Coinly.Application.Transactions.CreateExpense;
using Aurora.Coinly.Application.UnitTests.Categories;

namespace Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense;

public sealed class CreateExpenseTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateExpenseTransactionHandler _handler;

    public CreateExpenseTransactionHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(CategoryCommandData.Today);
        _handler = new CreateExpenseTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryRequiredError_When_IdBelongsToCategory()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryRequired);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_IdBelongsToCategoryOfOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnInvalidTypeError_When_SubcategoryIsIncome()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.InvalidType);
    }

    private static CreateExpenseTransactionCommand GetCommand(Guid subcategoryId) => new(
        subcategoryId,
        Guid.NewGuid(),
        "Gasolina",
        CategoryCommandData.Today,
        "USD",
        25m,
        null,
        false,
        null);

    private void SeedCategories(params Category[] categories)
    {
        _dbContext.Seed(c => c.Categories, categories);
        _dbContext.Seed(c => c.Subcategories, categories.SelectMany(x => x.Subcategories));
    }
}
