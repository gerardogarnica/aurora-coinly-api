using Aurora.Coinly.Application.SavingsContributions.SetLastMonth;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.SetLastMonth;

public sealed class SetSavingsContributionLastMonthHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly SetSavingsContributionLastMonthHandler _handler;

    public SetSavingsContributionLastMonthHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new SetSavingsContributionLastMonthHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_SetLastMonth_When_ContributionIsOwn()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        contribution.LastMonth.Should().Be(SavingsContributionCommandData.Month(6));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnAlreadyExistsError_When_ItReachesAnotherContribution()
    {
        // Arrange
        Wallet wallet = SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId);
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(wallet, lastMonth: SavingsContributionCommandData.Month(5));
        SavingsContribution nextContribution = SavingsContributionCommandData.GetContribution(wallet, startMonth: SavingsContributionCommandData.Month(8));
        _dbContext.Seed(c => c.SavingsContributions, contribution, nextContribution);

        // Act
        Result result = await SetLastMonth(contribution, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.AlreadyExists);
        contribution.LastMonth.Should().Be(SavingsContributionCommandData.Month(5));
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_LastMonthIsBeforeStart()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.UserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.LastMonthBeforeStart);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(SavingsContributionCommandData.GetWallet(SavingsContributionCommandData.OtherUserId));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        // Act
        Result result = await SetLastMonth(contribution, SavingsContributionCommandData.Month(6));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.NotFound);
        contribution.LastMonth.Should().BeNull();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private Task<Result> SetLastMonth(SavingsContribution contribution, DateOnly? lastMonth) =>
        _handler.Handle(new SetSavingsContributionLastMonthCommand(contribution.Id, lastMonth), CancellationToken.None);
}
