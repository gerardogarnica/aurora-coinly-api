using Aurora.Coinly.Application.SavingsContributions.ChangeAmount;

namespace Aurora.Coinly.Application.UnitTests.SavingsContributions.ChangeAmount;

public sealed class ChangeSavingsContributionAmountHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ChangeSavingsContributionAmountHandler _handler;

    public ChangeSavingsContributionAmountHandlerTests()
    {
        _userContext.UserId.Returns(SavingsContributionCommandData.UserId);
        _dateTimeService.UtcNow.Returns(SavingsContributionCommandData.UtcNow);
        _dateTimeService.Today.Returns(SavingsContributionCommandData.Today);
        _handler = new ChangeSavingsContributionAmountHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ChangeAmountFromThatMonth_When_ContributionIsOwn()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeTrue();
        contribution.GetAmount(SavingsContributionCommandData.Month(4))!.Amount.Should().Be(400m);
        contribution.GetAmount(SavingsContributionCommandData.Month(5))!.Amount.Should().Be(450m);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnDomainError_When_MonthHasPassed()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.UserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(2));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(RecurringAmountErrors.MonthInPast);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_ContributionBelongsToOtherUser()
    {
        // Arrange
        SavingsContribution contribution = SeedContribution(SavingsContributionCommandData.OtherUserId);

        // Act
        Result result = await ChangeAmount(contribution, SavingsContributionCommandData.Month(5));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(SavingsContributionErrors.NotFound);
        contribution.Amounts.Should().ContainSingle();
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private SavingsContribution SeedContribution(Guid userId)
    {
        SavingsContribution contribution = SavingsContributionCommandData.GetContribution(
            SavingsContributionCommandData.GetWallet(userId),
            startMonth: SavingsContributionCommandData.Month(1));
        _dbContext.Seed(c => c.SavingsContributions, contribution);

        return contribution;
    }

    private Task<Result> ChangeAmount(SavingsContribution contribution, DateOnly fromMonth) =>
        _handler.Handle(new ChangeSavingsContributionAmountCommand(contribution.Id, 450m, fromMonth), CancellationToken.None);
}
