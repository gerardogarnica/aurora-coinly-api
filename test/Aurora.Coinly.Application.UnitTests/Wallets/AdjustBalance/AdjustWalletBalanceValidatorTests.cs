using System.Globalization;
using Aurora.Coinly.Application.Wallets.AdjustBalance;

namespace Aurora.Coinly.Application.UnitTests.Wallets.AdjustBalance;

public sealed class AdjustWalletBalanceValidatorTests
{
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly AdjustWalletBalanceValidator _validator;

    public AdjustWalletBalanceValidatorTests()
    {
        _dateTimeService.Today.Returns(WalletCommandData.Today);
        _validator = new AdjustWalletBalanceValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_AcceptOnlyTodayOrYesterday_When_ValidatingAdjustedOn(int daysFromToday, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            85m,
            WalletCommandData.Today.AddDays(daysFromToday),
            null);

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("-50.25", true)]
    [InlineData("9999999.99", true)]
    [InlineData("-9999999.99", true)]
    [InlineData("10000000", false)]
    [InlineData("-10000000", false)]
    [InlineData("85.123", false)]
    public void Should_AcceptSignedAmounts_When_TheyFitTheColumn(string balance, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            decimal.Parse(balance, CultureInfo.InvariantCulture),
            WalletCommandData.Today,
            null);

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Theory]
    [InlineData(WalletHistory.MaxDescriptionLength, true)]
    [InlineData(WalletHistory.MaxDescriptionLength + 1, false)]
    public void Should_LimitTheNotes_When_TheyAreTooLong(int length, bool isValid)
    {
        // Arrange
        var command = new AdjustWalletBalanceCommand(
            Guid.NewGuid(),
            85m,
            WalletCommandData.Today,
            new string('a', length));

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }
}
