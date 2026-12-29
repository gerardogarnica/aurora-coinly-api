using Aurora.Coinly.Application.Abstractions.Validations;
using FluentValidation;

namespace Aurora.Coinly.Application.UnitTests.Abstractions.Validations;

public sealed class LocalDateRuleExtensionsTests
{
    private static readonly DateOnly UtcToday = new(2027, 4, 1);

    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();

    public LocalDateRuleExtensionsTests() => _dateTimeService.Today.Returns(UtcToday);

    [Theory]
    [InlineData(null, true)]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void Should_AcceptTheLocalDayOfAnyTimeZone_When_ValidatingADate(int? daysFromToday, bool isValid)
    {
        // Arrange
        DateOnly? today = daysFromToday is null ? null : UtcToday.AddDays(daysFromToday.Value);
        var validator = new InlineValidator<DateHolder>();
        validator.RuleFor(x => x.Today).MustBeLocalToday(_dateTimeService);

        // Act & Assert
        validator.Validate(new DateHolder(today)).IsValid.Should().Be(isValid);
    }

    private sealed record DateHolder(DateOnly? Today);
}
