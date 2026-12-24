using System.Globalization;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

public class BillingCycleTests
{
    [Theory]
    [InlineData(1, 31)]
    [InlineData(31, 1)]
    [InlineData(20, 5)]
    public void Create_Should_SetProperties(int statementCutoffDay, int suggestedPaymentDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.StatementCutoffDay.Should().Be(statementCutoffDay);
        result.Value.SuggestedPaymentDay.Should().Be(suggestedPaymentDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_Should_Fail_WhenStatementCutoffDayIsOutOfRange(int statementCutoffDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(statementCutoffDay, 5);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BillingCycleErrors.InvalidStatementCutoffDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Create_Should_Fail_WhenSuggestedPaymentDayIsOutOfRange(int suggestedPaymentDay)
    {
        // Arrange

        // Act
        Result<BillingCycle> result = BillingCycle.Create(20, suggestedPaymentDay);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(BillingCycleErrors.InvalidSuggestedPaymentDay);
    }

    [Theory]
    [InlineData(20, 5, "2026-03-10", "2026-04-05")]
    [InlineData(20, 5, "2026-03-20", "2026-05-05")]
    [InlineData(20, 5, "2026-03-31", "2026-05-05")]
    [InlineData(20, 5, "2026-12-25", "2027-02-05")]
    [InlineData(15, 31, "2026-04-10", "2026-04-30")]
    [InlineData(15, 31, "2027-01-20", "2027-02-28")]
    [InlineData(15, 31, "2028-01-20", "2028-02-29")]
    [InlineData(31, 10, "2026-04-29", "2026-05-10")]
    [InlineData(31, 10, "2026-04-30", "2026-06-10")]
    public void GetMaxPaymentDate_Should_ReturnPaymentDayOfItsStatement(
        int statementCutoffDay,
        int suggestedPaymentDay,
        string transactionDate,
        string expectedDate)
    {
        // Arrange
        BillingCycle billingCycle = BillingCycle.Create(statementCutoffDay, suggestedPaymentDay).Value;

        // Act
        DateOnly maxPaymentDate = billingCycle.GetMaxPaymentDate(
            DateOnly.Parse(transactionDate, CultureInfo.InvariantCulture));

        // Assert
        maxPaymentDate.Should().Be(DateOnly.Parse(expectedDate, CultureInfo.InvariantCulture));
    }
}
