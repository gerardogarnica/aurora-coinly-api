using Aurora.Coinly.Application.Categories.ArchiveSubcategory;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Budgets;

namespace Aurora.Coinly.Application.UnitTests.Categories.ArchiveSubcategory;

public sealed class ArchiveSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveSubcategoryHandler _handler;

    public ArchiveSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
        _handler = new ArchiveSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_EndOnlyItsBudgetThisMonth_When_SubcategoryIsActive()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Víveres", TransactionType.Expense, "Supermercado", "Tiendas");
        Subcategory subcategory = category.Subcategories.First();
        Budget budget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(1));
        Budget other = BudgetCommandData.GetBudget(category.Subcategories.Last());
        _dbContext.Seed(c => c.Categories, category);
        _dbContext.Seed(c => c.Budgets, budget, other);

        // Act
        Result result = await Archive(subcategory);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.IsArchived.Should().BeTrue();
        budget.LastMonth.Should().Be(BudgetCommandData.Month(3));
        other.LastMonth.Should().BeNull();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_EndItsGoalThisMonth_When_SubcategoryIsActive()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(CategoryCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act
        Result result = await Archive(subcategory);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(AnnualGoalCommandData.Month(3));
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(CategoryCommandData.OtherUserId);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await Archive(subcategory);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        subcategory.IsArchived.Should().BeFalse();
        budget.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> Archive(Subcategory subcategory) => _handler.Handle(
        new ArchiveSubcategoryCommand(subcategory.CategoryId, subcategory.Id),
        CancellationToken.None);
}
