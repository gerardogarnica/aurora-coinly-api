namespace Aurora.Coinly.Domain.UnitTests.Shared;

public class DateRangeTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 31);

    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange

        // Act
        Result<DateRange> result = DateRange.Create(Start, End);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Start.Should().Be(Start);
        result.Value.End.Should().Be(End);
        result.Value.TotalDays.Should().Be(31);
    }

    [Fact]
    public void Create_Should_Succeed_WhenStartEqualsEnd()
    {
        // Arrange

        // Act
        Result<DateRange> result = DateRange.Create(Start, Start);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.TotalDays.Should().Be(1);
    }

    [Fact]
    public void Create_Should_Fail_WhenStartIsAfterEnd()
    {
        // Arrange

        // Act
        Result<DateRange> result = DateRange.Create(End, Start);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(DateRangeErrors.StartAfterEnd);
    }

    [Theory]
    [InlineData(2026, 2, 28)]
    [InlineData(2028, 2, 29)]
    [InlineData(2026, 12, 31)]
    public void OfMonth_Should_CoverTheWholeMonth(int year, int month, int lastDay)
    {
        // Act
        var range = DateRange.OfMonth(new DateOnly(year, month, 15));

        // Assert
        range.Start.Should().Be(new DateOnly(year, month, 1));
        range.End.Should().Be(new DateOnly(year, month, lastDay));
    }

    [Fact]
    public void OfYear_Should_CoverTheWholeYear()
    {
        // Act
        var range = DateRange.OfYear(2028);

        // Assert
        range.Start.Should().Be(new DateOnly(2028, 1, 1));
        range.End.Should().Be(new DateOnly(2028, 12, 31));
        range.TotalDays.Should().Be(366);
    }
}
