using Aurora.Coinly.Application.Wallets.Create;

namespace Aurora.Coinly.Application.UnitTests.Wallets.Create;

public sealed class CreateWalletValidatorTests
{
    private static readonly CreateWalletCommand ValidCommand = new(
        "Banco",
        "USD",
        500m,
        WalletType.Daily,
        null,
        false,
        WalletCommandData.IconValue,
        WalletCommandData.ColorValue,
        null,
        WalletCommandData.Today);

    private readonly CreateWalletValidator _validator = new();

    [Fact]
    public void Should_BeValid_When_DataIsComplete()
    {
        // Act & Assert
        _validator.Validate(ValidCommand).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Should_BeInvalid_When_TypeIsMissing()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Type = null }, nameof(CreateWalletCommand.Type));
    }

    [Fact]
    public void Should_BeInvalid_When_TypeIsNotInTheList()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Type = (WalletType)99 }, nameof(CreateWalletCommand.Type));
    }

    [Fact]
    public void Should_BeInvalid_When_PurposeIsNotInTheList()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Purpose = (SavingsPurpose)99 }, nameof(CreateWalletCommand.Purpose));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not Valid")]
    public void Should_BeInvalid_When_IconIsMissingOrMalformed(string? icon)
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Icon = icon! }, nameof(CreateWalletCommand.Icon));
    }

    [Fact]
    public void Should_BeInvalid_When_InitialBalanceIsNegative()
    {
        // Act & Assert
        AssertInvalid(ValidCommand with { Amount = -1m }, nameof(CreateWalletCommand.Amount));
    }

    private void AssertInvalid(CreateWalletCommand command, string propertyName)
    {
        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().OnlyContain(x => x.PropertyName == propertyName);
    }
}
