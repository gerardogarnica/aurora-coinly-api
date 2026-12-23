using Aurora.Coinly.Application.Methods.Archive;

namespace Aurora.Coinly.Application.UnitTests.Methods.Archive;

public sealed class ArchivePaymentMethodHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly ArchivePaymentMethodHandler _handler;

    public ArchivePaymentMethodHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _dateTimeService.UtcNow.Returns(PaymentMethodCommandData.UtcNow);
        _handler = new ArchivePaymentMethodHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ArchiveMethod_When_MethodIsActive()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId, true);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ArchivePaymentMethodCommand(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        method.IsArchived.Should().BeTrue();
        method.IsDefault.Should().BeFalse();
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_MethodBelongsToOtherUser()
    {
        // Arrange
        PaymentMethod method = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, method);

        // Act
        Result result = await _handler.Handle(new ArchivePaymentMethodCommand(method.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NotFound);
        method.IsArchived.Should().BeFalse();
    }
}
