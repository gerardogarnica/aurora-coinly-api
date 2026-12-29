using Aurora.Coinly.Application.AnnualGoals.GetById;
using Aurora.Coinly.Application.UnitTests.Transactions;

namespace Aurora.Coinly.Application.UnitTests.AnnualGoals.GetById;

public sealed class GetAnnualGoalByIdHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetAnnualGoalByIdHandler _handler;

    public GetAnnualGoalByIdHandlerTests()
    {
        _userContext.UserId.Returns(AnnualGoalCommandData.UserId);
        _dbContext.Seed(c => c.Transactions);
        _handler = new GetAnnualGoalByIdHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_ReturnThePurchasesThatAddUpToWhatWasSpent()
    {
        // Arrange
        Subcategory subcategory = AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId);
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(subcategory);
        goal.ChangeAmount(1800m, AnnualGoalCommandData.Month(7), AnnualGoalCommandData.Today, AnnualGoalCommandData.UtcNow);
        Transaction trip = TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 900m);
        Transaction hotel = TransactionCommandData.GetPaidTransaction(subcategory, new DateOnly(2026, 1, 5), 100m);
        _dbContext.Seed(c => c.AnnualGoals, goal);
        _dbContext.Seed(
            c => c.Transactions,
            trip,
            hotel,
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2026, 3, 10), 9m, "EUR"),
            TransactionCommandData.GetPendingExpense(subcategory, new DateOnly(2027, 1, 1), 9m));

        // Act
        Result<AnnualGoalResponse> result = await GetGoal(goal, 2026);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        AnnualGoalResponse response = result.Value;
        response.Year.Should().Be(2026);
        response.Category.SubcategoryName.Should().Be("Viajes");
        (response.Goal, response.Spent, response.Remaining).Should().Be((1800m, 1000m, 800m));
        response.Contributions.Select(x => x.Amount).Distinct().Should().Equal(100m, 200m);
        response.Amounts.Should().Equal(
            new AnnualGoalAmountResponse(AnnualGoalCommandData.Month(1), 1200m),
            new AnnualGoalAmountResponse(AnnualGoalCommandData.Month(7), 1800m));
        response.Purchases.Select(x => x.TransactionId).Should().Equal(hotel.Id, trip.Id);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ItIsNotInForceThatYear()
    {
        // Arrange
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.UserId));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act & Assert
        (await GetGoal(goal, 2025)).Error.Should().Be(AnnualGoalErrors.NotFound);
        (await GetGoal(goal, 2027)).IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_GoalBelongsToOtherUser()
    {
        // Arrange
        AnnualGoal goal = AnnualGoalCommandData.GetAnnualGoal(AnnualGoalCommandData.GetSubcategory(AnnualGoalCommandData.OtherUserId));
        _dbContext.Seed(c => c.AnnualGoals, goal);

        // Act
        Result<AnnualGoalResponse> result = await GetGoal(goal, 2026);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(AnnualGoalErrors.NotFound);
    }

    private Task<Result<AnnualGoalResponse>> GetGoal(AnnualGoal goal, int year) =>
        _handler.Handle(new GetAnnualGoalByIdQuery(goal.Id, year), CancellationToken.None);
}
