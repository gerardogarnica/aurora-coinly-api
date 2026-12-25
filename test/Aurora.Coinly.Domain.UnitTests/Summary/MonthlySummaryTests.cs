using Aurora.Coinly.Domain.Summary;
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Summary;

public class MonthlySummaryTests : BaseTest
{
    private const int Year = 2026;

    [Fact]
    public void Create_Should_ReturnTheTwelveMonthsInZero()
    {
        // Arrange
        var userId = UserData.GetUser().Id;

        // Act
        var summaries = MonthlySummary.Create(userId, Year, Currency.Eur.Code);

        // Assert
        summaries.Select(x => x.Month).Should().Equal(Enumerable.Range(1, 12));
        summaries.Should().OnlyContain(x =>
            x.UserId == userId &&
            x.Year == Year &&
            x.CurrencyCode == Currency.Eur.Code &&
            x.TotalIncome == 0m &&
            x.TotalExpense == 0m);
    }

    [Fact]
    public void SetTotals_Should_ReplaceThePreviousTotals()
    {
        // Arrange
        var summary = MonthlySummary.Create(UserData.GetUser().Id, Year, Currency.Usd.Code)[0];
        summary.SetTotals(500m, 100m);

        // Act
        summary.SetTotals(300m, 120.5m);

        // Assert
        summary.TotalIncome.Should().Be(300m);
        summary.TotalExpense.Should().Be(120.5m);
        summary.Balance.Should().Be(179.5m);
    }
}
