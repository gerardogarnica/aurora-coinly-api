using Aurora.Coinly.Application.Categories.LoadCatalog;

namespace Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog;

public sealed class StarterCategoryCatalogTests
{
    [Fact]
    public void Should_BuildEveryEntry_When_CreatedThroughTheDomain()
    {
        foreach (StarterCategoryCatalog.CatalogCategory entry in StarterCategoryCatalog.Categories)
        {
            // Arrange: Value throws on a failed result, so check both before building the category
            Result<Icon> icon = Icon.Create(entry.Icon);
            Result<Color> color = Color.Create(entry.Color);
            icon.IsSuccessful.Should().BeTrue(entry.Icon);
            color.IsSuccessful.Should().BeTrue(entry.Color);

            // Act
            Result<Category> category = Category.Create(
                CategoryCommandData.UserId,
                entry.Name,
                entry.Type,
                icon.Value,
                color.Value,
                null,
                [.. entry.Subcategories.Select(x => (x.Name, x.BudgetType))],
                CategoryCommandData.UtcNow);

            // Assert
            category.IsSuccessful.Should().BeTrue(entry.Name);
            category.Value.Subcategories.Should().HaveCount(entry.Subcategories.Count);
        }
    }

    [Theory]
    [InlineData(TransactionType.Expense, 13, 69)]
    [InlineData(TransactionType.Income, 3, 10)]
    public void Should_HaveExpectedCounts_When_GroupedByType(
        TransactionType type,
        int categoryCount,
        int subcategoryCount)
    {
        // Act
        var entries = StarterCategoryCatalog.Categories.Where(x => x.Type == type).ToList();

        // Assert
        entries.Should().HaveCount(categoryCount);
        entries.Sum(x => x.Subcategories.Count).Should().Be(subcategoryCount);
    }

    [Fact]
    public void Should_HaveUniqueCategoryNames_When_ComparedWithinType()
    {
        // Act
        var groups = StarterCategoryCatalog.Categories
            .GroupBy(x => (x.Type, Name: x.Name.ToUpperInvariant()))
            .ToList();

        // Assert
        groups.Should().OnlyContain(x => x.Count() == 1);
    }

    [Fact]
    public void Should_NotOfferSavingAsExpense_When_ListingExpenses()
    {
        // Act
        var expenses = StarterCategoryCatalog.Categories.Where(x => x.Type is TransactionType.Expense).ToList();

        // Assert
        expenses.Should().NotContain(x => x.Name == "Ahorro e inversión");
        expenses.SelectMany(x => x.Subcategories).Select(x => x.Name).Should().NotContain(["Ahorro", "Fondo de emergencia", "Inversiones"]);
        expenses.Single(x => x.Subcategories.Any(s => s.Name == "Bienes raíces")).Name.Should().Be("Finanzas e impuestos");
    }

    [Fact]
    public void Should_GiveABudgetTypeOnlyToExpenses_When_ListingSubcategories()
    {
        // Act
        ILookup<TransactionType, BudgetType?> budgetTypes = StarterCategoryCatalog.Categories
            .SelectMany(x => x.Subcategories, (category, subcategory) => (category.Type, subcategory.BudgetType))
            .ToLookup(x => x.Type, x => x.BudgetType);

        // Assert
        budgetTypes[TransactionType.Expense].Should().NotContainNulls();
        budgetTypes[TransactionType.Expense].Distinct().Should().HaveCount(3);
        budgetTypes[TransactionType.Income].Should().OnlyContain(x => x == null);
    }

    [Fact]
    public void Should_GiveEachCategoryADistinctColor_When_ComparingAllEntries()
    {
        // Act
        var colors = StarterCategoryCatalog.Categories.Select(x => x.Color.ToUpperInvariant()).ToList();

        // Assert
        colors.Should().HaveCount(16);
        colors.Should().OnlyHaveUniqueItems();
    }
}
