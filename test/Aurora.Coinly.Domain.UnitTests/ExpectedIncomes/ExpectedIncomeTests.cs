namespace Aurora.Coinly.Domain.UnitTests.ExpectedIncomes;

public class ExpectedIncomeTests : BaseTest
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Money Amount = new(2500m, Currency.Usd);
    private static readonly DateOnly StartMonth = new(2026, 3, 1);
    private static readonly DateOnly Today = new(2026, 3, 15);
    private static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_RepeatEveryMonthUntilItChangesOrEnds()
    {
        // Arrange
        var income = CreateIncome().Value;

        // Act
        income.ChangeAmount(2700m, StartMonth.AddMonths(2), Today, UtcNow);
        income.SetLastMonth(StartMonth.AddMonths(5), Today, UtcNow);

        // Assert
        income.UserId.Should().Be(UserId);
        income.Currency.Should().Be(Currency.Usd);
        income.CreatedOnUtc.Should().Be(UtcNow);
        income.GetAmount(StartMonth.AddMonths(-1)).Should().BeNull();
        income.GetAmount(StartMonth.AddMonths(1)).Should().Be(Amount);
        income.GetAmount(StartMonth.AddMonths(5))!.Amount.Should().Be(2700m);
        income.GetAmount(StartMonth.AddMonths(6)).Should().BeNull();
    }

    [Fact]
    public void Create_Should_Fail_WhenDataIsInvalid()
    {
        AssertFails(CreateIncome(0m), RecurringAmountErrors.InvalidAmount);
        AssertFails(CreateIncome(startMonth: StartMonth.AddMonths(-1)), RecurringAmountErrors.MonthInPast);
        AssertFails(CreateIncome(lastMonth: StartMonth.AddMonths(-1)), RecurringAmountErrors.LastMonthBeforeStart);
    }

    private static Result<ExpectedIncome> CreateIncome(
        decimal amount = 2500m,
        DateOnly? startMonth = null,
        DateOnly? lastMonth = null) => ExpectedIncome.Create(
            UserId,
            new Money(amount, Currency.Usd),
            startMonth ?? StartMonth,
            lastMonth,
            Today,
            UtcNow);

    private static void AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
    }
}
