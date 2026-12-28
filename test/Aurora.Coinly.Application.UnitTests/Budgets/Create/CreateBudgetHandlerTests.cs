using Aurora.Coinly.Application.Budgets.Create;

namespace Aurora.Coinly.Application.UnitTests.Budgets.Create;

public sealed class CreateBudgetHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateBudgetHandler _handler;

    public CreateBudgetHandlerTests()
    {
        _userContext.UserId.Returns(BudgetCommandData.UserId);
        _dateTimeService.UtcNow.Returns(BudgetCommandData.UtcNow);
        _dateTimeService.Today.Returns(BudgetCommandData.Today);
        _handler = new CreateBudgetHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_AddBudget_When_SubcategoryHasNone()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3), BudgetCommandData.Month(8));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Budgets.Received(1).Add(Arg.Is<Budget>(x =>
            x.Id == result.Value &&
            x.UserId == BudgetCommandData.UserId &&
            x.SubcategoryId == subcategory.Id &&
            x.LastMonth == BudgetCommandData.Month(8) &&
            x.GetAmount(BudgetCommandData.Month(3)) == new Money(450m, Currency.Eur)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_AddBudget_When_TheOtherOneHasEnded()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory, BudgetCommandData.GetBudget(
            subcategory,
            startMonth: BudgetCommandData.Month(1),
            lastMonth: BudgetCommandData.Month(2)));

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_MonthsOverlapInOtherCurrency()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId);
        SeedData(subcategory, BudgetCommandData.GetBudget(subcategory, startMonth: BudgetCommandData.Month(6)));

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, BudgetErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_SubcategoryIsOccasional()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.UserId, BudgetType.Occasional);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, BudgetErrors.TypeNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = BudgetCommandData.GetSubcategory(BudgetCommandData.OtherUserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, BudgetCommandData.Month(3));

        // Assert
        await AssertFails(result, CategoryErrors.SubcategoryNotFound);
    }

    private void SeedData(Subcategory subcategory, params Budget[] budgets)
    {
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);
        _dbContext.Seed(c => c.Budgets, budgets);
    }

    private Task<Result<Guid>> Create(Guid subcategoryId, DateOnly startMonth, DateOnly? lastMonth = null) => _handler.Handle(
        new CreateBudgetCommand(subcategoryId, "EUR", 450m, startMonth, lastMonth),
        CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
