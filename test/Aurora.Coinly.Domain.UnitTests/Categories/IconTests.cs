namespace Aurora.Coinly.Domain.UnitTests.Categories;

public class IconTests
{
    [Theory]
    [InlineData("car")]
    [InlineData("shopping-cart")]
    [InlineData("tag2")]
    public void Create_Should_KeepValue_WhenFormatIsValid(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be(value);
    }

    [Fact]
    public void Create_Should_TrimValue()
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create("  car  ");

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be("car");
    }

    [Fact]
    public void Create_Should_Succeed_WhenValueHasMaxLength()
    {
        // Arrange
        string value = new('a', Icon.MaxLength);

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenValueIsEmpty(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.Required);
    }

    [Fact]
    public void Create_Should_Fail_WhenValueIsTooLong()
    {
        // Arrange
        string value = new('a', Icon.MaxLength + 1);

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.TooLong);
    }

    [Theory]
    [InlineData("Car")]
    [InlineData("shopping cart")]
    [InlineData("-car")]
    [InlineData("car-")]
    [InlineData("shopping--cart")]
    [InlineData("carro_rojo")]
    public void Create_Should_Fail_WhenFormatIsInvalid(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.InvalidFormat);
    }

    [Fact]
    public void ImplicitConversion_Should_ReturnValue()
    {
        // Arrange
        Icon icon = Icon.Create("car").Value;

        // Act
        string value = icon;

        // Assert
        value.Should().Be("car");
    }
}
