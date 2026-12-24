using Aurora.Coinly.Domain.UnitTests.Wallets;
using Aurora.Coinly.Domain.Wallets;

namespace Aurora.Coinly.Domain.UnitTests.Methods;

public class PaymentMethodTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties_WhenTypeIsImmediate()
    {
        // Arrange
        var wallet = WalletData.GetWallet();

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Name.Should().Be(PaymentMethodData.Name);
        result.Value.IsDefault.Should().Be(PaymentMethodData.IsDefault);
        result.Value.Type.Should().Be(PaymentMethodType.Immediate);
        result.Value.WalletId.Should().Be(wallet.Id);
        result.Value.Wallet.Should().Be(wallet);
        result.Value.BillingCycle.Should().BeNull();
        result.Value.Notes.Should().Be(PaymentMethodData.Notes);
        result.Value.IsArchived.Should().BeFalse();
        result.Value.CreatedOnUtc.Should().Be(PaymentMethodData.CreatedOnUtc);
    }

    [Fact]
    public void Create_Should_SetProperties_WhenTypeIsCredit()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Type.Should().Be(PaymentMethodType.Credit);
        result.Value.WalletId.Should().BeNull();
        result.Value.Wallet.Should().BeNull();
        result.Value.BillingCycle.Should().Be(PaymentMethodData.BillingCycle);
    }

    [Fact]
    public void Create_Should_TrimName()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            "  Visa  ");

        // Assert
        result.Value.Name.Should().Be("Visa");
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsEmpty()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            "   ");

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NameRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenNameIsTooLong()
    {
        // Arrange
        string name = new('a', PaymentMethod.MaxNameLength + 1);

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            null,
            PaymentMethodData.BillingCycle,
            name);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.NameTooLong);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasNoWallet()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, null, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasArchivedWallet()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        wallet.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, wallet, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasBillingCycle()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Immediate,
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.BillingCycleNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenCreditHasWallet()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(
            PaymentMethodType.Credit,
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Create_Should_Fail_WhenCreditHasNoBillingCycle()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Credit, null, null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.BillingCycleRequired);
    }

    [Fact]
    public void Update_Should_ReplaceWallet_WhenTypeIsImmediate()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
        var updatedWallet = WalletData.GetWallet();

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            updatedWallet,
            null,
            "Updated Notes",
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.Name.Should().Be("Updated Name");
        paymentMethod.Type.Should().Be(PaymentMethodType.Immediate);
        paymentMethod.WalletId.Should().Be(updatedWallet.Id);
        paymentMethod.Wallet.Should().Be(updatedWallet);
        paymentMethod.Notes.Should().Be("Updated Notes");
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Update_Should_ReplaceBillingCycle_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        BillingCycle updatedBillingCycle = BillingCycle.Create(10, 25).Value;

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            null,
            updatedBillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.Type.Should().Be(PaymentMethodType.Credit);
        paymentMethod.BillingCycle.Should().Be(updatedBillingCycle);
        paymentMethod.WalletId.Should().BeNull();
    }

    [Fact]
    public void Update_Should_Fail_WhenImmediateHasNoWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();

        // Act
        var result = paymentMethod.Update("Updated Name", null, null, null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletRequired);
        paymentMethod.Name.Should().Be(PaymentMethodData.Name);
    }

    [Fact]
    public void Update_Should_Fail_WhenCreditHasWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            WalletData.GetWallet(),
            PaymentMethodData.BillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Update_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = paymentMethod.Update(
            "Updated Name",
            null,
            PaymentMethodData.BillingCycle,
            null,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Archive_Should_ArchiveAndRemoveDefaultMark()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.ArchivedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Archive_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Act
        var result = paymentMethod.Archive(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void Reactivate_Should_KeepWalletAndNotRestoreDefaultMark()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.ArchivedOnUtc.Should().BeNull();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.WalletId.Should().Be(wallet.Id);
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void Reactivate_Should_Succeed_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.BillingCycle.Should().Be(PaymentMethodData.BillingCycle);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
        wallet.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        paymentMethod.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Create_Should_Fail_WhenImmediateHasSavingsWallet()
    {
        // Arrange

        // Act
        var result = PaymentMethodData.CreatePaymentMethod(PaymentMethodType.Immediate, WalletData.GetSavingsWallet(), null);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
    }

    [Fact]
    public void Update_Should_Fail_WhenNewWalletIsSavings()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);

        // Act
        var result = paymentMethod.Update(
            PaymentMethodData.Name,
            WalletData.GetSavingsWallet(),
            null,
            PaymentMethodData.Notes,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
        paymentMethod.WalletId.Should().Be(wallet.Id);
    }

    [Fact]
    public void Update_Should_Fail_WhenNewWalletIsArchived()
    {
        // Arrange
        var wallet = WalletData.GetWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);

        // Act
        var result = paymentMethod.Update(
            PaymentMethodData.Name,
            WalletData.GetArchivedWallet(),
            null,
            PaymentMethodData.Notes,
            PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.IsArchived);
        paymentMethod.WalletId.Should().Be(wallet.Id);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenNewWalletIsSavings()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(WalletData.GetSavingsWallet(), PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(WalletErrors.SavingsCannotPay);
        paymentMethod.IsArchived.Should().BeTrue();
    }

    [Fact]
    public void Reactivate_Should_ReplaceWallet_WhenWalletIsGiven()
    {
        // Arrange
        var wallet = WalletData.GetEmptyWallet();
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod(wallet);
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);
        wallet.Archive(PaymentMethodData.CreatedOnUtc);
        var newWallet = WalletData.GetWallet();

        // Act
        var result = paymentMethod.Reactivate(newWallet, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsArchived.Should().BeFalse();
        paymentMethod.WalletId.Should().Be(newWallet.Id);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenCreditGetsWallet()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.Reactivate(WalletData.GetWallet(), PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.WalletNotAllowed);
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenIsNotArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.Reactivate(null, PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsNotArchived);
    }

    [Fact]
    public void SetAsDefault_Should_SetProperties()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        var result = paymentMethod.SetAsDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeTrue();
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void SetAsDefault_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void SetAsNotDefault_Should_SetProperties()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.SetAsDefault(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsNotDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        paymentMethod.IsDefault.Should().BeFalse();
        paymentMethod.UpdatedOnUtc.Should().Be(PaymentMethodData.UpdatedOnUtc);
    }

    [Fact]
    public void SetAsNotDefault_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();
        paymentMethod.Archive(PaymentMethodData.CreatedOnUtc);

        // Act
        var result = paymentMethod.SetAsNotDefault(PaymentMethodData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(PaymentMethodErrors.IsArchived);
    }

    [Fact]
    public void GetMaxPaymentDate_Should_UseBillingCycle_WhenTypeIsCredit()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetPaymentMethod();

        // Act
        DateOnly maxPaymentDate = paymentMethod.GetMaxPaymentDate(new DateOnly(2026, 3, 10));

        // Assert
        maxPaymentDate.Should().Be(new DateOnly(2026, 4, 5));
    }

    [Fact]
    public void GetMaxPaymentDate_Should_ReturnTransactionDate_WhenTypeIsImmediate()
    {
        // Arrange
        var paymentMethod = PaymentMethodData.GetImmediatePaymentMethod();
        var transactionDate = new DateOnly(2026, 3, 10);

        // Act
        DateOnly maxPaymentDate = paymentMethod.GetMaxPaymentDate(transactionDate);

        // Assert
        maxPaymentDate.Should().Be(transactionDate);
    }
}
