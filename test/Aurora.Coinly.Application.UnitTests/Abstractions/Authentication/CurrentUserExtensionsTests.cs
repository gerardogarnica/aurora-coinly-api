using Aurora.Coinly.Application.UnitTests.Users;

namespace Aurora.Coinly.Application.UnitTests.Abstractions.Authentication;

public sealed class CurrentUserExtensionsTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();

    [Fact]
    public async Task Should_ReturnCurrentUser_When_UserExists()
    {
        // Arrange
        User user = UserCommandData.GetUser();
        _userContext.UserId.Returns(user.Id);

        _dbContext.Seed(c => c.Users, user);

        // Act
        Result<User> result = await _dbContext.GetCurrentUserAsync(_userContext, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().BeSameAs(user);
    }

    [Fact]
    public async Task Should_ReturnUserNotFoundError_When_UserDoesNotExist()
    {
        // Arrange
        User user = UserCommandData.GetUser();
        _userContext.UserId.Returns(Guid.NewGuid());

        _dbContext.Seed(c => c.Users, user);

        // Act
        Result<User> result = await _dbContext.GetCurrentUserAsync(_userContext, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(UserErrors.NotFound);
    }
}
