using Aurora.Coinly.Application.Categories.Archive;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Categories.Archive;

public sealed class ArchiveCategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveCategoryHandler _handler;

    public ArchiveCategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
        _handler = new ArchiveCategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveCategory_When_CategoryIsActive()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.IsArchived.Should().BeTrue();
        category.ArchivedOnUtc.Should().Be(CategoryCommandData.UtcNow);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_EndItsBudgetsThisMonth_When_CategoryIsActive()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
        Budget current = BudgetCommandData.GetBudget(category.Subcategories.First());
        Budget future = BudgetCommandData.GetBudget(category.Subcategories.Last(), startMonth: BudgetCommandData.Month(4));
        Budget other = BudgetCommandData.GetBudget(BudgetCommandData.GetSubcategory(CategoryCommandData.UserId));
        _dbContext.Seed(c => c.Categories, category);
        _dbContext.Seed(c => c.Budgets, current, future, other);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        current.LastMonth.Should().Be(BudgetCommandData.Month(3));
        other.LastMonth.Should().BeNull();
        _dbContext.Budgets.Received(1).Remove(Arg.Any<Budget>());
        _dbContext.Budgets.Received(1).Remove(future);
    }

    [Fact]
    public async Task Should_EndItsGoalsThisMonth_When_CategoryIsActive()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(CategoryCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(subcategory.CategoryId), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        category.IsArchived.Should().BeFalse();
    }
}
