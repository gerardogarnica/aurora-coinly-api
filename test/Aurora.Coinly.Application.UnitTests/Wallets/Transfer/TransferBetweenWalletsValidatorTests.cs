using Aurora.Coinly.Application.Wallets.Transfer;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Transfer;

public sealed class TransferBetweenWalletsValidatorTests
{
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly TransferBetweenWalletsValidator _validator;

    public TransferBetweenWalletsValidatorTests()
    {
        _dateTimeService.Today.Returns(WalletCommandData.Today);
        _validator = new TransferBetweenWalletsValidator(_dateTimeService);
    }

    [Theory]
    [InlineData(-30, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Should_RejectOnlyFutureDates_When_ValidatingTransferredOn(int daysFromToday, bool isValid)
    {
        // Arrange
        TransferBetweenWalletsCommand command = GetCommand(200m, WalletCommandData.Today.AddDays(daysFromToday));

        // Act & Assert
        _validator.Validate(command).IsValid.Should().Be(isValid);
    }

    [Fact]
    public void Should_BeInvalid_When_DateIsMissing()
    {
        // Act & Assert
        _validator.Validate(GetCommand(200m, default)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Should_BeInvalid_When_AmountIsNotPositive(int amount)
    {
        // Act & Assert
        _validator.Validate(GetCommand(amount, WalletCommandData.Today)).IsValid.Should().BeFalse();
    }

    private static TransferBetweenWalletsCommand GetCommand(decimal amount, DateOnly transferredOn) =>
        new(Guid.NewGuid(), Guid.NewGuid(), amount, transferredOn);
}
