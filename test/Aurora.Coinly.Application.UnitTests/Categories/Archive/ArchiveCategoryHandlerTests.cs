using Aurora.Coinly.Application.Categories.Archive;

namespace Aurora.Coinly.Application.UnitTests.Categories.Archive;

public sealed class ArchiveCategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchiveCategoryHandler _handler;

    public ArchiveCategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new ArchiveCategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveCategory_When_CategoryIsActive()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.IsArchived.Should().BeTrue();
        category.ArchivedOnUtc.Should().Be(CategoryCommandData.UtcNow);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_CategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        _dbContext.Seed(c => c.Categories, category);

        // Act
        Result result = await _handler.Handle(new ArchiveCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        category.IsArchived.Should().BeFalse();
    }
}
