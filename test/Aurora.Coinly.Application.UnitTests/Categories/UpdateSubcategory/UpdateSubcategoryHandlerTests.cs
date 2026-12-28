using Aurora.Coinly.Application.Categories.UpdateSubcategory;
using Aurora.Coinly.Application.UnitTests.AnnualGoals;
using Aurora.Coinly.Application.UnitTests.Budgets;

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
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _dbContext.Seed(c => c.AnnualGoals);
        _dbContext.Seed(c => c.Budgets);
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
    public async Task Should_EndItsBudgetInThePreviousMonth_When_ItBecomesOccasional()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Fixed);
        Budget budget = BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(1));
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        Result result = await Update(subcategory, subcategory.Name, BudgetType.Occasional);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        budget.LastMonth.Should().Be(BudgetCommandData.Month(2));
        budget.GetAmount(BudgetCommandData.Month(2)).Should().NotBeNull();
    }

    [Fact]
    public async Task Should_RemoveItsBudget_When_ItBecomesOccasionalInItsFirstMonth()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Variable);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        await Update(subcategory, subcategory.Name, BudgetType.Occasional);

        // Assert
        _dbContext.Budgets.Received(1).Remove(budget);
    }

    [Fact]
    public async Task Should_KeepItsBudget_When_ItChangesBetweenFixedAndVariable()
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Fixed);
        Budget budget = BudgetCommandData.GetBudget(subcategory);
        _dbContext.Seed(c => c.Budgets, budget);

        // Act
        await Update(subcategory, subcategory.Name, BudgetType.Variable);

        // Assert
        budget.LastMonth.Should().BeNull();
        _dbContext.Budgets.DidNotReceive().Remove(Arg.Any<Budget>());
    }

    [Theory]
    [InlineData(BudgetType.Fixed, 2)]
    [InlineData(BudgetType.Occasional, null)]
    public async Task Should_EndItsGoalInThePreviousMonth_When_ItIsNoLongerOccasional(BudgetType budgetType, int? lastMonth)
    {
        // Arrange
        Subcategory subcategory = SeedSubcategory(CategoryCommandData.UserId, BudgetType.Occasional);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act
        Result result = await Update(subcategory, subcategory.Name, budgetType);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        goal.LastMonth.Should().Be(lastMonth is null ? null : AnnualGoalCommandData.Month(lastMonth.Value));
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
