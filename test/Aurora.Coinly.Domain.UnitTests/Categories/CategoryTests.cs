using Aurora.Coinly.Domain.UnitTests.Methods;
using Aurora.Coinly.Domain.UnitTests.Transactions;
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Categories;

public class CategoryTests : BaseTest
{
    [Fact]
    public void Create_Should_SetProperties()
    {
        // Arrange
        var userId = UserData.GetUser().Id;

        // Act
        var result = Category.Create(
            userId,
            CategoryData.Name,
            TransactionType.Expense,
            CategoryData.Icon,
            CategoryData.Color,
            CategoryData.Notes,
            [(CategoryData.SubcategoryName, BudgetType.Variable), (CategoryData.SecondSubcategoryName, BudgetType.Occasional)],
            CategoryData.CreatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        var category = result.Value;
        category.UserId.Should().Be(userId);
        category.Name.Should().Be(CategoryData.Name);
        category.Type.Should().Be(TransactionType.Expense);
        category.Icon.Should().Be(CategoryData.Icon);
        category.Color.Should().Be(CategoryData.Color);
        category.Notes.Should().Be(CategoryData.Notes);
        category.IsArchived.Should().BeFalse();
        category.CreatedOnUtc.Should().Be(CategoryData.CreatedOnUtc);
        category.UpdatedOnUtc.Should().BeNull();
        category.Subcategories.Select(x => x.Name).Should().Equal(CategoryData.SubcategoryName, CategoryData.SecondSubcategoryName);
        category.Subcategories.Select(x => x.BudgetType).Should().Equal(BudgetType.Variable, BudgetType.Occasional);
        category.Subcategories.Should().AllSatisfy(x =>
        {
            x.CategoryId.Should().Be(category.Id);
            x.Type.Should().Be(TransactionType.Expense);
            x.IsArchived.Should().BeFalse();
        });
    }

    [Fact]
    public void Create_Should_Fail_WhenSubcategoryNamesAreRepeated()
    {
        // Arrange

        // Act
        var result = Category.Create(
            UserData.GetUser().Id,
            CategoryData.Name,
            TransactionType.Expense,
            CategoryData.Icon,
            CategoryData.Color,
            CategoryData.Notes,
            [("Peajes", BudgetType.Variable), ("peajes", BudgetType.Fixed)],
            CategoryData.CreatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
    }

    [Fact]
    public void Create_Should_Fail_WhenExpenseSubcategoryHasNoBudgetType()
    {
        // Arrange

        // Act
        var result = CategoryData.CreateCategory(
            TransactionType.Expense,
            (CategoryData.SubcategoryName, BudgetType.Variable),
            (CategoryData.SecondSubcategoryName, null));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.BudgetTypeRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenIncomeSubcategoryHasBudgetType()
    {
        // Arrange

        // Act
        var result = CategoryData.CreateCategory(TransactionType.Income, ("Sueldo", BudgetType.Fixed));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.BudgetTypeNotAllowed);
    }

    [Theory]
    [InlineData(BudgetType.Fixed)]
    [InlineData(BudgetType.Variable)]
    [InlineData(BudgetType.Occasional)]
    public void AddSubcategory_Should_SetBudgetType(BudgetType budgetType)
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.AddSubcategory("Matrícula", budgetType, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.BudgetType.Should().Be(budgetType);
    }

    [Theory]
    [InlineData(TransactionType.Expense, null)]
    [InlineData(TransactionType.Income, BudgetType.Fixed)]
    public void AddSubcategory_Should_Fail_WhenBudgetTypeDoesNotMatchTheCategory(TransactionType type, BudgetType? budgetType)
    {
        // Arrange
        var category = CategoryData.GetCategory(type);

        // Act
        var result = category.AddSubcategory("Otra", budgetType, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(type is TransactionType.Expense
            ? CategoryErrors.BudgetTypeRequired
            : CategoryErrors.BudgetTypeNotAllowed);
        category.Subcategories.Should().HaveCount(2);
    }

    [Fact]
    public void BudgetType_Should_StayTheSame_WhenSubcategoryIsMovedArchivedOrReactivated()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Occasional);
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");

        // Act
        subcategory.Category.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);
        target.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);
        target.ReactivateSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Assert
        subcategory.CategoryId.Should().Be(target.Id);
        subcategory.IsAvailable.Should().BeTrue();
        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
    }

    [Fact]
    public void Update_Should_SetProperties()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var icon = Icon.Create("bus").Value;
        var color = Color.Create("#FF0000").Value;

        // Act
        var result = category.Update("Movilidad", icon, color, "Updated notes", CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.Name.Should().Be("Movilidad");
        category.Icon.Should().Be(icon);
        category.Color.Should().Be(color);
        category.Notes.Should().Be("Updated notes");
        category.Type.Should().Be(TransactionType.Expense);
        category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
    }

    [Fact]
    public void AddSubcategory_Should_InheritCategoryType()
    {
        // Arrange
        var category = CategoryData.GetCategory(TransactionType.Income);

        // Act
        var result = category.AddSubcategory("Bonos", null, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Name.Should().Be("Bonos");
        result.Value.Type.Should().Be(TransactionType.Income);
        result.Value.BudgetType.Should().BeNull();
        result.Value.CategoryId.Should().Be(category.Id);
        category.Subcategories.Should().Contain(result.Value);
        category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
    }

    [Fact]
    public void AddSubcategory_Should_Fail_WhenNameExists()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.AddSubcategory(CategoryData.SubcategoryName.ToUpperInvariant(), BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
        category.Subcategories.Should().HaveCount(2);
    }

    [Fact]
    public void UpdateSubcategory_Should_ChangeOnlyTheBudgetType_WhenNameIsTheSame()
    {
        // Arrange
        var subcategory = CategoryData.GetSubcategory(BudgetType.Variable);
        var category = subcategory.Category;
        var transaction = TransactionData.GetTransaction(subcategory, PaymentMethodData.GetPaymentMethod());

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Occasional, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.BudgetType.Should().Be(BudgetType.Occasional);
        subcategory.Name.Should().Be(CategoryData.SubcategoryName);
        subcategory.CategoryId.Should().Be(category.Id);
        transaction.SubcategoryId.Should().Be(subcategory.Id);
    }

    [Theory]
    [InlineData(TransactionType.Expense, null)]
    [InlineData(TransactionType.Income, BudgetType.Fixed)]
    public void UpdateSubcategory_Should_Fail_WhenBudgetTypeDoesNotMatchTheCategory(TransactionType type, BudgetType? budgetType)
    {
        // Arrange
        var category = CategoryData.GetCategory(type);
        var subcategory = category.Subcategories.First();
        var previousBudgetType = subcategory.BudgetType;

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", budgetType, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(type is TransactionType.Expense
            ? CategoryErrors.BudgetTypeRequired
            : CategoryErrors.BudgetTypeNotAllowed);
        subcategory.Name.Should().Be(CategoryData.SubcategoryName);
        subcategory.BudgetType.Should().Be(previousBudgetType);
    }

    [Fact]
    public void UpdateSubcategory_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, subcategory.Name, BudgetType.Occasional, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
        subcategory.BudgetType.Should().Be(BudgetType.Variable);
    }

    [Fact]
    public void UpdateSubcategory_Should_SetName()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.Name.Should().Be("Gasolina");
        subcategory.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
    }

    [Fact]
    public void UpdateSubcategory_Should_Fail_WhenSubcategoryNotFound()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.UpdateSubcategory(Guid.NewGuid(), "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public void UpdateSubcategory_Should_Fail_WhenNameExists()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, CategoryData.SecondSubcategoryName, BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
    }

    [Fact]
    public void MoveSubcategory_Should_MoveSubcategoryToTarget()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");
        var subcategory = source.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);

        // Act
        var result = source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        source.Subcategories.Should().NotContain(subcategory);
        target.Subcategories.Should().Contain(subcategory);
        subcategory.CategoryId.Should().Be(target.Id);
        subcategory.Category.Should().BeSameAs(target);
        subcategory.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        source.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        target.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
    }

    [Fact]
    public void MoveSubcategory_Should_KeepTransactionsInMovedSubcategory()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");
        var subcategory = source.Subcategories.First();
        var transaction = TransactionData.GetTransaction(subcategory, PaymentMethodData.GetPaymentMethod());

        // Act
        source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        transaction.SubcategoryId.Should().Be(subcategory.Id);
        transaction.Subcategory.CategoryId.Should().Be(target.Id);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenTargetIsSameCategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.MoveSubcategory(subcategory.Id, category, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SameCategory);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenTargetHasOtherType()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Income, "Sueldo");
        var subcategory = source.Subcategories.First();

        // Act
        var result = source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.TypeMismatch);
        source.Subcategories.Should().Contain(subcategory);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenSubcategoryNotFound()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");

        // Act
        var result = source.MoveSubcategory(Guid.NewGuid(), target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenNameExistsInTarget()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "peajes");
        var subcategory = source.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);

        // Act
        var result = source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
        source.Subcategories.Should().Contain(subcategory);
    }

    [Fact]
    public void Archive_Should_MakeSubcategoriesUnavailable()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.Archive(CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.IsArchived.Should().BeTrue();
        category.ArchivedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        category.Subcategories.Should().AllSatisfy(x =>
        {
            x.IsArchived.Should().BeFalse();
            x.IsAvailable.Should().BeFalse();
        });
    }

    [Fact]
    public void Archive_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.Archive(CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void Reactivate_Should_RestoreOnlySubcategoriesArchivedWithCategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var fuel = category.Subcategories.Single(x => x.Name == CategoryData.SubcategoryName);
        var tolls = category.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);
        category.ArchiveSubcategory(tolls.Id, CategoryData.UpdatedOnUtc);
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.Reactivate(CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        category.IsArchived.Should().BeFalse();
        category.ArchivedOnUtc.Should().BeNull();
        fuel.IsAvailable.Should().BeTrue();
        tolls.IsArchived.Should().BeTrue();
        tolls.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void Reactivate_Should_Fail_WhenIsNotArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.Reactivate(CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsNotArchived);
    }

    [Fact]
    public void ArchiveSubcategory_Should_ArchiveOnlySubcategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var fuel = category.Subcategories.Single(x => x.Name == CategoryData.SubcategoryName);
        var tolls = category.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);

        // Act
        var result = category.ArchiveSubcategory(tolls.Id, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        tolls.IsArchived.Should().BeTrue();
        tolls.ArchivedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        category.IsArchived.Should().BeFalse();
        fuel.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void ArchiveSubcategory_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Act
        var result = category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void ReactivateSubcategory_Should_MakeSubcategoryAvailable()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Act
        var result = category.ReactivateSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.IsArchived.Should().BeFalse();
        subcategory.ArchivedOnUtc.Should().BeNull();
        subcategory.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void ReactivateSubcategory_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.ReactivateSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void ReactivateSubcategory_Should_Fail_WhenSubcategoryIsNotArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.ReactivateSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsNotArchived);
    }

    [Fact]
    public void Update_Should_Fail_WhenIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.Update("Movilidad", CategoryData.Icon, CategoryData.Color, null, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void AddSubcategory_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(CategoryData.UpdatedOnUtc);

        // Act
        var result = category.AddSubcategory("Parqueo", BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void UpdateSubcategory_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Act
        var result = category.UpdateSubcategory(subcategory.Id, "Gasolina", BudgetType.Variable, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenTargetIsArchived()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");
        target.Archive(CategoryData.UpdatedOnUtc);
        var subcategory = source.Subcategories.First();

        // Act
        var result = source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void MoveSubcategory_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var source = CategoryData.GetCategory();
        var target = CategoryData.GetCategoryWithSubcategories(TransactionType.Expense, "Mantenimiento");
        var subcategory = source.Subcategories.First();
        source.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Act
        var result = source.MoveSubcategory(subcategory.Id, target, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }

[Fact]
public void Create_Should_TrimNames()
{
    // Arrange

    // Act
    var result = Category.Create(
        UserData.GetUser().Id,
        "  Transporte  ",
        TransactionType.Expense,
        CategoryData.Icon,
        CategoryData.Color,
        CategoryData.Notes,
        [(" Combustible ", BudgetType.Variable)],
        CategoryData.CreatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeTrue();
    result.Value.Name.Should().Be("Transporte");
    result.Value.Subcategories.Should().ContainSingle(x => x.Name == "Combustible");
}

[Theory]
[InlineData("")]
[InlineData("   ")]
public void Create_Should_Fail_WhenNameIsEmpty(string name)
{
    // Arrange

    // Act
    var result = Category.Create(
        UserData.GetUser().Id,
        name,
        TransactionType.Expense,
        CategoryData.Icon,
        CategoryData.Color,
        CategoryData.Notes,
        [],
        CategoryData.CreatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.NameRequired);
}

[Fact]
public void Create_Should_Fail_WhenNameIsTooLong()
{
    // Arrange
    string name = new('a', Category.MaxNameLength + 1);

    // Act
    var result = Category.Create(
        UserData.GetUser().Id,
        name,
        TransactionType.Expense,
        CategoryData.Icon,
        CategoryData.Color,
        CategoryData.Notes,
        [],
        CategoryData.CreatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.NameTooLong);
}

[Theory]
[InlineData("")]
[InlineData("   ")]
public void Create_Should_Fail_WhenSubcategoryNameIsEmpty(string subcategoryName)
{
    // Arrange

    // Act
    var result = Category.Create(
        UserData.GetUser().Id,
        CategoryData.Name,
        TransactionType.Expense,
        CategoryData.Icon,
        CategoryData.Color,
        CategoryData.Notes,
        [(subcategoryName, BudgetType.Variable)],
        CategoryData.CreatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameRequired);
}

[Fact]
public void Create_Should_Fail_WhenSubcategoryNamesDifferOnlyBySpaces()
{
    // Arrange

    // Act
    var result = Category.Create(
        UserData.GetUser().Id,
        CategoryData.Name,
        TransactionType.Expense,
        CategoryData.Icon,
        CategoryData.Color,
        CategoryData.Notes,
        [("Peajes", BudgetType.Variable), (" peajes ", BudgetType.Fixed)],
        CategoryData.CreatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
}

[Fact]
public void Update_Should_TrimName()
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.Update("  Movilidad  ", CategoryData.Icon, CategoryData.Color, null, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeTrue();
    category.Name.Should().Be("Movilidad");
}

[Theory]
[InlineData("")]
[InlineData("   ")]
public void Update_Should_Fail_WhenNameIsEmpty(string name)
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.Update(name, CategoryData.Icon, CategoryData.Color, null, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.NameRequired);
    category.Name.Should().Be(CategoryData.Name);
}

[Fact]
public void Update_Should_Fail_WhenNameIsTooLong()
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.Update(new string('a', Category.MaxNameLength + 1), CategoryData.Icon, CategoryData.Color, null, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.NameTooLong);
    category.Name.Should().Be(CategoryData.Name);
}

[Fact]
public void AddSubcategory_Should_TrimName()
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.AddSubcategory("  Estacionamiento  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeTrue();
    result.Value.Name.Should().Be("Estacionamiento");
}

[Theory]
[InlineData("")]
[InlineData("   ")]
public void AddSubcategory_Should_Fail_WhenNameIsEmpty(string name)
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.AddSubcategory(name, BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameRequired);
    category.Subcategories.Should().HaveCount(2);
}

[Fact]
public void AddSubcategory_Should_Fail_WhenNameIsTooLong()
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.AddSubcategory(new string('a', Subcategory.MaxNameLength + 1), BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameTooLong);
    category.Subcategories.Should().HaveCount(2);
}

[Fact]
public void AddSubcategory_Should_Fail_WhenNameExistsWithSpaces()
{
    // Arrange
    var category = CategoryData.GetCategory();

    // Act
    var result = category.AddSubcategory($"  {CategoryData.SubcategoryName}  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
    category.Subcategories.Should().HaveCount(2);
}

[Fact]
public void UpdateSubcategory_Should_TrimName()
{
    // Arrange
    var category = CategoryData.GetCategory();
    var subcategory = category.Subcategories.First();

    // Act
    var result = category.UpdateSubcategory(subcategory.Id, "  Gasolina  ", BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeTrue();
    subcategory.Name.Should().Be("Gasolina");
}

[Theory]
[InlineData("")]
[InlineData("   ")]
public void UpdateSubcategory_Should_Fail_WhenNameIsEmpty(string name)
{
    // Arrange
    var category = CategoryData.GetCategory();
    var subcategory = category.Subcategories.First();

    // Act
    var result = category.UpdateSubcategory(subcategory.Id, name, BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameRequired);
    subcategory.Name.Should().Be(CategoryData.SubcategoryName);
}

[Fact]
public void UpdateSubcategory_Should_Fail_WhenNameIsTooLong()
{
    // Arrange
    var category = CategoryData.GetCategory();
    var subcategory = category.Subcategories.First();

    // Act
    var result = category.UpdateSubcategory(subcategory.Id, new string('a', Subcategory.MaxNameLength + 1), BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameTooLong);
    subcategory.Name.Should().Be(CategoryData.SubcategoryName);
}

[Fact]
public void UpdateSubcategory_Should_Fail_WhenNameExistsWithSpaces()
{
    // Arrange
    var category = CategoryData.GetCategory();
    var subcategory = category.Subcategories.First();

    // Act
    var result = category.UpdateSubcategory(subcategory.Id, $" {CategoryData.SecondSubcategoryName} ", BudgetType.Variable, CategoryData.UpdatedOnUtc);

    // Assert
    result.IsSuccessful.Should().BeFalse();
    result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
}
}
