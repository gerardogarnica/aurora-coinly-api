using Aurora.Coinly.Application.SavingsContributions.Discard;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.Discard;

public sealed class DiscardSavingsContributionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly DiscardSavingsContributionHandler _handler;

    public DiscardSavingsContributionHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new DiscardSavingsContributionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_RemoveContribution_When_ItStartedThisMonth()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId, startMonth: 3);

        // Act
        Result result = await Discard(contribution);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.SavingsContributions.Received(1).Remove(contribution);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_ItAlreadyCountedInAPastMonth()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId, startMonth: 2);

        // Act
        Result result = await Discard(contribution);

        // Assert
        await AssertFails(result, RecurringAmountErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.OtherUserId, startMonth: 3);

        // Act
        Result result = await Discard(contribution);

        // Assert
        await AssertFails(result, SavingsContributionErrors.NotFound);
    }

    private SavingsContribution SeedContribution(Guid userId, int startMonth)
    {
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
            SavingsContributionCommandData.GetWallet(userId),
            startMonth: SavingsContributionCommandData.Month(startMonth));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        return contribution;
    }

    private Task<Result> Discard(SavingsContribution contribution) =>
        _handler.Handle(new DiscardSavingsContributionCommand(contribution.Id), CancellationToken.None);

    private async Task AssertFails(Result result, BaseError error)
    {
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(error);
        _dbContext.SavingsContributions.DidNotReceive().Remove(Arg.Any<SavingsContribution>());
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
