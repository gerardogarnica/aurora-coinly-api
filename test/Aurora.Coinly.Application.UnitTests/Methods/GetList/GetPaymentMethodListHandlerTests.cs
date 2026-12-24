using Aurora.Coinly.Application.Methods.GetList;

namespace Aurora.Coinly.Application.UnitTests.Methods.GetList;

public sealed class GetPaymentMethodListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetPaymentMethodListHandler _handler;

    public GetPaymentMethodListHandlerTests()
    {
        _userContext.UserId.Returns(PaymentMethodCommandData.UserId);
        _handler = new GetPaymentMethodListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedMethods_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedActiveDebitAndArchivedVisa();

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        PaymentMethodSummaryResponse debit = result.Value.Should().ContainSingle().Subject;
        debit.Name.Should().Be("Débito");
        debit.Type.Should().Be(PaymentMethodType.Immediate);
        debit.Wallet!.Name.Should().Be("Banco");
        debit.Wallet.Icon.Should().Be("landmark");
    }

    [Fact]
    public async Task Should_ReturnArchivedMethods_When_ArchivedAreRequested()
    {
        // Arrange
        SeedActiveDebitAndArchivedVisa();

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().HaveCount(2);

        PaymentMethodSummaryResponse visa = result.Value.Single(x => x.Name == "Visa");
        visa.IsArchived.Should().BeTrue();
        visa.Wallet.Should().BeNull();
        visa.StatementCutoffDay.Should().Be(PaymentMethodCommandData.StatementCutoffDay);
        visa.SuggestedPaymentDay.Should().Be(PaymentMethodCommandData.SuggestedPaymentDay);
    }

    [Fact]
    public async Task Should_ExcludeMethodsOfOtherUsers()
    {
        // Arrange
        PaymentMethod other = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.OtherUserId);
        _dbContext.Seed(c => c.PaymentMethods, other);

        // Act
        Result<IReadOnlyCollection<PaymentMethodSummaryResponse>> result = await _handler.Handle(new GetPaymentMethodListQuery(true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    private void SeedActiveDebitAndArchivedVisa()
    {
        PaymentMethod debit = PaymentMethodCommandData.GetImmediateMethod(
            PaymentMethodCommandData.GetWallet(PaymentMethodCommandData.UserId));
        PaymentMethod visa = PaymentMethodCommandData.GetCreditMethod(PaymentMethodCommandData.UserId);
        visa.Archive(PaymentMethodCommandData.UtcNow);

        _dbContext.Seed(c => c.PaymentMethods, debit, visa);
    }
}
