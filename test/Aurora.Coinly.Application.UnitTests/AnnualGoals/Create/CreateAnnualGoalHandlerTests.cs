using Aurora.Coinly.Application.AnnualGoals.Create;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.Create;

public sealed class CreateAnnualGoalHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateAnnualGoalHandler _handler;

    public CreateAnnualGoalHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dateTimeService.UtcNow.Returns(AnnualGoalCommandData.UtcNow);
        _dateTimeService.Today.Returns(AnnualGoalCommandData.Today);
        _handler = new CreateAnnualGoalHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_TakeOffWhatWasSpentThisYearInItsCurrency()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory);
        SeedPurchases(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert: 600 - 100, in ten months
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Add(Arg.Is<AnnualGoal>(x =>
            x.Id == result.Value &&
            x.UserId == AnnualGoalCommandData.UserId &&
            x.SubcategoryId == subcategory.Id &&
            x.SpentBefore == new Money(100m, Currency.Usd) &&
            x.GetContribution(AnnualGoalCommandData.Month(3)) == new Money(50m, Currency.Usd)));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_TakeOffNothing_When_ItStartsNextYear()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory);
        SeedPurchases(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(1, 2027));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.AnnualGoals.Received(1).Add(Arg.Is<AnnualGoal>(x => x.SpentBefore.IsZero()));
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItHasAGoalInOtherCurrency()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        SeedData(subcategory, AnnualGoalCommandData.GetAnnualGoal(subcategory, currencyCode: "EUR"));

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, AnnualGoalErrors.AlreadyExists);
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_SubcategoryIsNotOccasional()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId, BudgetType.Fixed);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, AnnualGoalErrors.TypeNotAllowed);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId);
        SeedData(subcategory);

        // Act
        Result<Guid> result = await Create(subcategory.Id, AnnualGoalCommandData.Month(3));

        // Assert
        await AssertFails(result, CategoryErrors.SubcategoryNotFound);
    }

    private void SeedData(Subcategory subcategory, params AnnualGoal[] goals)
    {
        _dbContext.Seed(c => c.Categories, subcategory.Category);
        _dbContext.Seed(c => c.Subcategories, subcategory);
        _dbContext.Seed(c => c.Transactions);
        _dbContext.Seed(c => c.AnnualGoals, goals);
    }

    // 100 USD this year; the rest is from last year or in other currency
    private void SeedPurchases(Subcategory subcategory) => _dbContext.Seed(
        c => c.Transactions,
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 1, 1), 60m),
        TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 3, 15), 40m),
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 2, 1), 9m, "EUR"),
        TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2025, 12, 31), 9m));

    private Task<Result<Guid>> Create(Guid subcategoryId, DateOnly startMonth) =>
        _handler.Handle(new CreateAnnualGoalCommand(subcategoryId, "USD", 600m, startMonth), CancellationToken.None);

    private async Task AssertFails(Result<Guid> result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
