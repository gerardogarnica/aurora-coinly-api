# Categorías en dos niveles, archivado y desglose en el dashboard — Plan de implementación

**Fecha:** 2026-12-22
**Estado:** Implementado
**Tickets:** COI-1, COI-2, COI-4
**Rama:** `feature/category-redesign` · **PR:** #12
**Spec:** `docs/features/2026-001-category-redesign/category-redesign.design.md`

**Objetivo:** reemplazar las categorías planas por categorías con subcategorías, archivables y reactivables, con las transacciones siempre en una subcategoría y el dashboard desglosado por categoría y subcategoría.

**Arquitectura:** `Category` sigue siendo el agregado raíz y gana la entidad hija `Subcategory` (tabla `subcategories`) y el value object `Icon`. `Transaction` guarda solo `SubcategoryId` y deduce categoría y tipo a través de la subcategoría; `Budget` sigue atado a `CategoryId`. Una migración convierte los datos existentes creando una subcategoría "General" por categoría.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `domain-model.md`, `ef-core-queries.md`, `unit-tests.md`, `startup-and-migrations.md`, `build-and-packaging.md`): warnings como errores, handlers y validators `internal sealed`, filtro por `UserId`, `IDateTimeService` en lugar de `DateTime.UtcNow`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. La skill `unit-testing` dice que no hay proyecto de tests de Application: está desactualizada; los tests de handlers siguen `.claude/rules/unit-tests.md` (sección "Application tests").
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`, `git rm <fichero>` para los borrados), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión (`Co-Authored-By: ...` y `Claude-Session: ...`).
- **No entran en ningún commit** los cambios ajenos que ya hay en el árbol: `Directory.Build.props`, el borrado de `.agents/skills/fluentassertions/.gitignore`, `docs/reviews/short-term-remediation.md`, `docs/Egresos_clasificados.xlsx` (nunca se versiona), `src/Aurora.Coinly.Api/appsettings.Development.json` y `.claude/settings.local.json`.
- **La solución completa no compila entre la tarea 2 y la tarea 13.** El cambio de modelo cruza todas las capas, y cada capa se adapta en su propia tarea. Mientras tanto, cada tarea verifica con el proyecto de su capa: `test/Aurora.Coinly.Domain.UnitTests` (tareas 1–4, solo compila Domain), `test/Aurora.Coinly.Application.UnitTests` (tareas 5–11, compila Domain y Application) y `src/Aurora.Coinly.Infrastructure` (tarea 12). Desde la tarea 13 vale `dotnet test "Aurora Coinly.slnx"`. No hagas push de la rama antes de la tarea 13.
- En las tareas de dominio el test nuevo se ve fallar **por compilación**: el método o el tipo aún no existe, y un stub con parámetros sin usar tampoco compila (IDE0060/S1172 son errores aquí). El fallo esperado es `CS0117`/`CS1061`/`CS0246`/`CS1501` sobre el miembro nuevo; cualquier otro error de compilación es para parar.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad |
|---|---|---|
| `src/Aurora.Coinly.Domain/Categories/Icon.cs` | Crear | Value object del icono (formato y longitud) |
| `src/Aurora.Coinly.Domain/Categories/IconErrors.cs` | Crear | Errores `Icon.*` |
| `src/Aurora.Coinly.Domain/Categories/Category.cs` | Modificar | Agregado: subcategorías, edición, mover, archivar y reactivar |
| `src/Aurora.Coinly.Domain/Categories/Subcategory.cs` | Crear | Entidad hija: nombre, archivado propio, tipo y disponibilidad derivados |
| `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs` | Modificar | Catálogo de errores nuevo |
| `src/Aurora.Coinly.Domain/Categories/CategoryGroup.cs` | Borrar | Grupos fijos eliminados |
| `src/Aurora.Coinly.Domain/Transactions/Transaction.cs` | Modificar | Apunta a `Subcategory`; `Remove`/`UndoPayment` sin plazo de categoría |
| `src/Aurora.Coinly.Domain/Budgets/Budget.cs` | Modificar | Asigna por la categoría de la subcategoría |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs` | Crear | Tests de `Icon` |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs` | Modificar | Builders de categorías con subcategorías |
| `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs` | Modificar | Tests del agregado |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs` | Modificar | Builders de transacciones sobre subcategorías |
| `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` | Modificar | `SubcategoryId`, `Remove` sin plazo, subcategoría archivada |
| `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs` | Modificar | Asignación desde cualquier subcategoría |
| `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs` | Modificar | `DbSet<Subcategory> Subcategories` |
| `src/Aurora.Coinly.Application/Abstractions/Validations/IconRuleExtensions.cs` | Crear | `MustBeValidIcon()` |
| `src/Aurora.Coinly.Application/Categories/CategoryModel.cs` | Modificar | `CategoryModel`, `SubcategoryModel`, `ToModel` |
| `src/Aurora.Coinly.Application/Categories/Create/*` | Modificar | Crear categoría con icono y subcategorías; nombre único |
| `src/Aurora.Coinly.Application/Categories/Update/*` | Modificar | Editar categoría; nombre único |
| `src/Aurora.Coinly.Application/Categories/Delete/*` | Borrar | Eliminar se reemplaza por archivar |
| `src/Aurora.Coinly.Application/Categories/GetList/*` | Modificar | Lista con subcategorías, filtros `Type` y `ShowArchived` |
| `src/Aurora.Coinly.Application/Categories/GetById/GetCategoryByIdHandler.cs` | Modificar | Incluye subcategorías |
| `src/Aurora.Coinly.Application/Categories/CreateSubcategory/*` | Crear | Crear subcategoría |
| `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/*` | Crear | Renombrar subcategoría |
| `src/Aurora.Coinly.Application/Categories/MoveSubcategory/*` | Crear | Mover subcategoría |
| `src/Aurora.Coinly.Application/Categories/Archive/*`, `Reactivate/*` | Crear | Archivar y reactivar categoría |
| `src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/*`, `ReactivateSubcategory/*` | Crear | Archivar y reactivar subcategoría |
| `src/Aurora.Coinly.Application/Transactions/CreateExpense/*`, `CreateIncome/*` | Modificar | `SubcategoryId` y sus errores |
| `src/Aurora.Coinly.Application/Transactions/TransactionModel.cs` | Modificar | `TransactionCategoryModel` con categoría y subcategoría |
| `src/Aurora.Coinly.Application/Transactions/GetById/GetTransactionByIdHandler.cs`, `GetList/*` | Modificar | Proyección y filtros nuevos |
| `src/Aurora.Coinly.Application/Transactions/Process/ProcessTransactionPaymentHandler.cs`, `Remove/RemoveTransactionHandler.cs`, `UndoPayment/UndoTransactionPaymentHandler.cs` | Modificar | Includes y firma de `Remove` |
| `src/Aurora.Coinly.Application/Budgets/AddTransaction/AddTransactionToBudgetHandler.cs`, `RemoveTransaction/RemoveTransactionFromBudgetHandler.cs`, `GetById/GetBudgetByIdHandler.cs`, `GetList/GetBudgetListHandler.cs` | Modificar | Búsqueda por la categoría de la subcategoría |
| `src/Aurora.Coinly.Application/Summary/AddTransaction/AddSummaryTransactionHandler.cs` | Modificar | Include de subcategoría y categoría |
| `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`, `GetSummary/GetDashboardSummaryHandler.cs` | Modificar | Desglose por categoría y subcategoría; sin grupos |
| `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs` | Modificar | Usings de Domain y de los helpers |
| `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs` | Crear | Datos fijos de categorías para tests de handlers |
| `test/Aurora.Coinly.Application.UnitTests/Categories/**/*Tests.cs` | Crear | Tests de `CreateCategory`, `MoveSubcategory`, `ArchiveCategory`, `GetCategoryList` |
| `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs` | Crear | Errores de subcategoría al registrar un gasto |
| `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs` | Crear | Desglose del dashboard |
| `src/Aurora.Coinly.Infrastructure/Configurations/CategoryConfiguration.cs` | Modificar | Icono, archivado, índice por usuario |
| `src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs` | Crear | Tabla `subcategories` |
| `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` | Modificar | FK a `subcategories` |
| `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs` | Modificar | `DbSet<Subcategory>` |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/*_RedesignCategories*.cs`, `ApplicationDbContextModelSnapshot.cs` | Crear / Modificar | Migración con conversión de datos |
| `src/Aurora.Coinly.Api/Endpoints/Categories/*.cs` | Crear / Modificar / Borrar | Endpoints de categorías y subcategorías |
| `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs`, `CreateIncomeTransaction.cs`, `GetTransactions.cs` | Modificar | `subcategoryId` y filtro `sid` |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Peticiones de ejemplo de las rutas nuevas |
| `.claude/rules/domain-model.md`, `.claude/rules/startup-and-migrations.md`, `CLAUDE.md` | Modificar | Documentan archivado, `Icon` y la migración |

`GetDashboardSummaryHandler.cs` ya pasa de 300 líneas; este plan no lo reparte.

## Tareas

### Tarea 1: value object `Icon`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Categories/Icon.cs`, `src/Aurora.Coinly.Domain/Categories/IconErrors.cs`
- Test: `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs`:

```csharp
namespace Aurora.Coinly.Domain.UnitTests.Categories;

public class IconTests
{
    [Theory]
    [InlineData("car")]
    [InlineData("shopping-cart")]
    [InlineData("tag2")]
    public void Create_Should_KeepValue_WhenFormatIsValid(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be(value);
    }

    [Fact]
    public void Create_Should_TrimValue()
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create("  car  ");

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be("car");
    }

    [Fact]
    public void Create_Should_Succeed_WhenValueHasMaxLength()
    {
        // Arrange
        string value = new('a', Icon.MaxLength);

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Value.Should().Be(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenValueIsEmpty(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.Required);
    }

    [Fact]
    public void Create_Should_Fail_WhenValueIsTooLong()
    {
        // Arrange
        string value = new('a', Icon.MaxLength + 1);

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.TooLong);
    }

    [Theory]
    [InlineData("Car")]
    [InlineData("shopping cart")]
    [InlineData("-car")]
    [InlineData("car-")]
    [InlineData("shopping--cart")]
    [InlineData("carro_rojo")]
    public void Create_Should_Fail_WhenFormatIsInvalid(string value)
    {
        // Arrange

        // Act
        Result<Icon> result = Icon.Create(value);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(IconErrors.InvalidFormat);
    }

    [Fact]
    public void ImplicitConversion_Should_ReturnValue()
    {
        // Arrange
        Icon icon = Icon.Create("car").Value;

        // Act
        string value = icon;

        // Assert
        value.Should().Be("car");
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Domain.UnitTests`. Fallo esperado: `CS0246` (no existen `Icon` ni `IconErrors`).
- [x] Implementar `src/Aurora.Coinly.Domain/Categories/IconErrors.cs`:

```csharp
namespace Aurora.Coinly.Domain.Categories;

public static class IconErrors
{
    public static readonly BaseError Required = BaseError.Validation(
        "Icon.Required",
        "The icon is required");

    public static readonly BaseError TooLong = BaseError.Validation(
        "Icon.TooLong",
        $"The icon cannot exceed {Icon.MaxLength} characters");

    public static readonly BaseError InvalidFormat = BaseError.Validation(
        "Icon.InvalidFormat",
        "The icon can only contain lowercase letters, digits and single hyphens between them");
}
```

  y `src/Aurora.Coinly.Domain/Categories/Icon.cs`:

```csharp
using System.Text.RegularExpressions;

namespace Aurora.Coinly.Domain.Categories;

public sealed partial record Icon : IValueObject
{
    public const int MaxLength = 50;
    public const string Pattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    public string Value { get; init; }

    private Icon(string value) => Value = value;

    public static Result<Icon> Create(string icon)
    {
        if (string.IsNullOrWhiteSpace(icon))
        {
            return Result.Fail<Icon>(IconErrors.Required);
        }

        icon = icon.Trim();

        if (icon.Length > MaxLength)
        {
            return Result.Fail<Icon>(IconErrors.TooLong);
        }

        if (!IconRegex().IsMatch(icon))
        {
            return Result.Fail<Icon>(IconErrors.InvalidFormat);
        }

        return new Icon(icon);
    }

    public static implicit operator string(Icon icon) => icon.Value;

    public override string ToString() => Value;

    [GeneratedRegex(Pattern, RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex IconRegex();
}
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Domain.UnitTests` y `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build --filter-class "Aurora.Coinly.Domain.UnitTests.Categories.IconTests"` (sale con 0).
- [x] Commit: `Add Icon value object for categories` con `src/Aurora.Coinly.Domain/Categories/Icon.cs`, `src/Aurora.Coinly.Domain/Categories/IconErrors.cs`, `test/Aurora.Coinly.Domain.UnitTests/Categories/IconTests.cs` y este plan.

### Tarea 2: categorías con subcategorías en el dominio

**Skill:** `domain-entity`

Reescribe `Category`, crea `Subcategory`, quita `CategoryGroup`, `MaxDaysToReverse` y el borrado, y pasa `Transaction` y `Budget` a la subcategoría. Desde aquí Application, Infrastructure y Api no compilan hasta sus tareas.

> Desviación consciente de `domain-entity`: `Subcategory.Create` recibe el objeto `Category` y no solo su `Guid`, porque `Subcategory.Type` y, desde la tarea 4, `Subcategory.IsAvailable` se leen de la categoría en memoria.

**Ficheros:**
- Crear: `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`
- Modificar: `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`, `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`, `src/Aurora.Coinly.Domain/Budgets/Budget.cs`
- Borrar: `src/Aurora.Coinly.Domain/Categories/CategoryGroup.cs`
- Test: `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs`, `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`, `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`, `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`, `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`

- [x] Escribir los tests que fallan. Reemplaza `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryData.cs`:

```csharp
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Categories;

internal static class CategoryData
{
    public const string Name = "Transporte";
    public static readonly Icon Icon = Icon.Create("car").Value;
    public static readonly Color Color = Color.Create("#000000").Value;
    public const string? Notes = "Notes of the category";
    public const string SubcategoryName = "Combustible";
    public const string SecondSubcategoryName = "Peajes";
    public static readonly DateTime CreatedOnUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime UpdatedOnUtc = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);

    public static Category GetCategory(TransactionType type = TransactionType.Expense) =>
        GetCategoryWithSubcategories(type, SubcategoryName, SecondSubcategoryName);

    public static Category GetCategoryWithSubcategories(TransactionType type, params string[] subcategoryNames) => Category.Create(
        UserData.GetUser().Id,
        Name,
        type,
        Icon,
        Color,
        Notes,
        subcategoryNames,
        CreatedOnUtc).Value;
}
```

  Reemplaza `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`:

```csharp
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
            [CategoryData.SubcategoryName, CategoryData.SecondSubcategoryName],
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
            ["Peajes", "peajes"],
            CategoryData.CreatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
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
        var result = category.AddSubcategory("Bonos", CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Name.Should().Be("Bonos");
        result.Value.Type.Should().Be(TransactionType.Income);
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
        var result = category.AddSubcategory(CategoryData.SubcategoryName.ToUpperInvariant(), CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
        category.Subcategories.Should().HaveCount(2);
    }

    [Fact]
    public void RenameSubcategory_Should_SetName()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.RenameSubcategory(subcategory.Id, "Gasolina", CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        subcategory.Name.Should().Be("Gasolina");
        subcategory.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
        category.UpdatedOnUtc.Should().Be(CategoryData.UpdatedOnUtc);
    }

    [Fact]
    public void RenameSubcategory_Should_Fail_WhenSubcategoryNotFound()
    {
        // Arrange
        var category = CategoryData.GetCategory();

        // Act
        var result = category.RenameSubcategory(Guid.NewGuid(), "Gasolina", CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public void RenameSubcategory_Should_Fail_WhenNameExists()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();

        // Act
        var result = category.RenameSubcategory(subcategory.Id, CategoryData.SecondSubcategoryName, CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNameAlreadyExists);
    }
}
```

  Reemplaza `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionData.cs`:

```csharp
using Aurora.Coinly.Domain.UnitTests.Users;

namespace Aurora.Coinly.Domain.UnitTests.Transactions;

internal static class TransactionData
{
    public const string Description = "Description of the transaction";
    public static readonly Money Amount = new(10.0m, Currency.Usd);
    public const string? Notes = "Notes of the category";

    public static Transaction GetTransaction(Category category, PaymentMethod paymentMethod) =>
        GetTransaction(category.Subcategories.First(), paymentMethod);

    public static Transaction GetTransaction(Subcategory subcategory, PaymentMethod paymentMethod) =>
        CreateTransaction(subcategory, paymentMethod, DateOnly.FromDateTime(DateTime.UtcNow)).Value;

    public static Result<Transaction> CreateTransaction(
        Subcategory subcategory,
        PaymentMethod? paymentMethod,
        DateOnly transactionDate) => Transaction.Create(
            UserData.GetUser().Id,
            Description,
            subcategory,
            transactionDate,
            transactionDate,
            Amount,
            paymentMethod,
            Notes,
            DateTime.UtcNow);
}
```

  En `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`:
  - en `Create_Should_SetProperties`, reemplaza `transaction.CategoryId.Should().Be(category.Id);` por:

```csharp
        transaction.SubcategoryId.Should().Be(category.Subcategories.First().Id);
        transaction.Type.Should().Be(TransactionType.Expense);
```

  - borra entero el test `Create_Should_Fail_WhenCategoryIsDeleted` (el borrado de categorías desaparece; la tarea 4 añade los casos de archivado);
  - reemplaza las cinco llamadas `transaction.Remove(DateTime.UtcNow, DateOnly.FromDateTime(DateTime.UtcNow))` por `transaction.Remove(DateTime.UtcNow)`;
  - añade al final de la clase:

```csharp
    [Fact]
    public void Remove_Should_SetProperties_WhenTransactionDateIsOld()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var transaction = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            new DateOnly(2020, 1, 1)).Value;

        // Act
        var result = transaction.Remove(DateTime.UtcNow);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        transaction.Status.Should().Be(TransactionStatus.Removed);
    }
```

  En `test/Aurora.Coinly.Domain.UnitTests/Budgets/BudgetTests.cs`, añade al final de la clase:

```csharp
    [Fact]
    public void AssignTransaction_Should_SetProperties_WhenTransactionIsInAnySubcategoryOfCategory()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var budget = BudgetData.GetBudget(category);
        var subcategory = category.Subcategories.Single(x => x.Name == CategoryData.SecondSubcategoryName);
        var transaction = TransactionData.GetTransaction(subcategory, PaymentMethodData.GetPaymentMethod());
        transaction.Pay(WalletData.GetWallet(), DateOnly.FromDateTime(DateTime.UtcNow), DateTime.UtcNow);

        // Act
        var result = budget.AssignTransaction(transaction);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.TransactionId.Should().Be(transaction.Id);
    }
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Domain.UnitTests`. Fallo esperado: errores de compilación sobre los miembros nuevos (`Icon`, `Subcategories`, `AddSubcategory`, `RenameSubcategory`, `SubcategoryId`, `CategoryErrors.SubcategoryNameAlreadyExists`, la firma de `Category.Create` y de `Transaction.Remove`).
- [x] Implementar. Reemplaza `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`:

```csharp
namespace Aurora.Coinly.Domain.Categories;

public static class CategoryErrors
{
    public static readonly BaseError NotFound = BaseError.NotFound(
        "Category.NotFound",
        "The category with the specified identifier was not found");

    public static readonly BaseError SubcategoryNotFound = BaseError.NotFound(
        "Category.SubcategoryNotFound",
        "The subcategory with the specified identifier was not found");

    public static readonly BaseError NameAlreadyExists = BaseError.Conflict(
        "Category.NameAlreadyExists",
        "A category of the same type with this name already exists");

    public static readonly BaseError SubcategoryNameAlreadyExists = BaseError.Conflict(
        "Category.SubcategoryNameAlreadyExists",
        "A subcategory with this name already exists in the category");

    public static readonly BaseError InvalidType = BaseError.Validation(
        "Category.InvalidType",
        "The subcategory type does not match the transaction type");

    public static readonly BaseError IsArchived = BaseError.Validation(
        "Category.IsArchived",
        "The category is archived");

    public static readonly BaseError IsNotArchived = BaseError.Validation(
        "Category.IsNotArchived",
        "The category is not archived");

    public static readonly BaseError SubcategoryIsArchived = BaseError.Validation(
        "Category.SubcategoryIsArchived",
        "The subcategory is archived");

    public static readonly BaseError SubcategoryIsNotArchived = BaseError.Validation(
        "Category.SubcategoryIsNotArchived",
        "The subcategory is not archived");

    public static readonly BaseError SubcategoryRequired = BaseError.Validation(
        "Category.SubcategoryRequired",
        "Transactions are registered in a subcategory, not in a category");

    public static readonly BaseError TypeMismatch = BaseError.Validation(
        "Category.TypeMismatch",
        "A subcategory can only be moved to a category of the same type");

    public static readonly BaseError SameCategory = BaseError.Validation(
        "Category.SameCategory",
        "The subcategory already belongs to the target category");
}
```

  Crea `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`:

```csharp
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Categories;

public sealed class Subcategory
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Name { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public Category Category { get; private set; } = null!;
    public TransactionType Type => Category.Type;

    private Subcategory()
    {
        Name = string.Empty;
    }

    internal static Subcategory Create(Category category, string name, DateTime createdOnUtc) => new()
    {
        Id = Guid.NewGuid(),
        CategoryId = category.Id,
        Name = name,
        IsArchived = false,
        CreatedOnUtc = createdOnUtc,
        Category = category
    };

    internal void Rename(string name, DateTime updatedOnUtc)
    {
        Name = name;
        UpdatedOnUtc = updatedOnUtc;
    }
}
```

  Reemplaza `src/Aurora.Coinly.Domain/Categories/Category.cs`:

```csharp
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Domain.Categories;

public sealed class Category : BaseEntity
{
    public const int MaxNameLength = 100;
    public const int MaxNotesLength = 1000;

    private readonly List<Subcategory> _subcategories = [];

    public Guid UserId { get; private set; }
    public string Name { get; private set; }
    public TransactionType Type { get; private set; }
    public Icon Icon { get; private set; }
    public Color Color { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }
    public DateTime? UpdatedOnUtc { get; private set; }
    public DateTime? ArchivedOnUtc { get; private set; }
    public IReadOnlyCollection<Subcategory> Subcategories => _subcategories.AsReadOnly();

    private Category() : base(Guid.NewGuid())
    {
        Name = string.Empty;
    }

    public static Result<Category> Create(
        Guid userId,
        string name,
        TransactionType type,
        Icon icon,
        Color color,
        string? notes,
        IReadOnlyCollection<string> subcategoryNames,
        DateTime createdOnUtc)
    {
        var category = new Category
        {
            UserId = userId,
            Name = name,
            Type = type,
            Icon = icon,
            Color = color,
            Notes = notes,
            IsArchived = false,
            CreatedOnUtc = createdOnUtc
        };

        foreach (string subcategoryName in subcategoryNames)
        {
            Result<Subcategory> result = category.AppendSubcategory(subcategoryName, createdOnUtc);
            if (!result.IsSuccessful)
            {
                return Result.Fail<Category>(result.Error);
            }
        }

        return category;
    }

    public Result<Category> Update(
        string name,
        Icon icon,
        Color color,
        string? notes,
        DateTime updatedOnUtc)
    {
        Name = name;
        Icon = icon;
        Color = color;
        Notes = notes;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Subcategory> AddSubcategory(string name, DateTime createdOnUtc)
    {
        Result<Subcategory> result = AppendSubcategory(name, createdOnUtc);
        if (result.IsSuccessful)
        {
            UpdatedOnUtc = createdOnUtc;
        }

        return result;
    }

    public Result<Category> RenameSubcategory(Guid subcategoryId, string name, DateTime updatedOnUtc)
    {
        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (HasSubcategoryNamed(name, subcategory.Id))
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        subcategory.Rename(name, updatedOnUtc);
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    private Result<Subcategory> AppendSubcategory(string name, DateTime createdOnUtc)
    {
        if (HasSubcategoryNamed(name, null))
        {
            return Result.Fail<Subcategory>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        var subcategory = Subcategory.Create(this, name, createdOnUtc);
        _subcategories.Add(subcategory);

        return subcategory;
    }

    private Subcategory? FindSubcategory(Guid subcategoryId) =>
        _subcategories.Find(x => x.Id == subcategoryId);

    private bool HasSubcategoryNamed(string name, Guid? excludedSubcategoryId) =>
        _subcategories.Exists(x =>
            x.Id != excludedSubcategoryId &&
            string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
}
```

  Borra `src/Aurora.Coinly.Domain/Categories/CategoryGroup.cs`.

  En `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`:
  - reemplaza `public Guid CategoryId { get; private set; }` por `public Guid SubcategoryId { get; private set; }`;
  - reemplaza `public TransactionType Type => Category.Type;` por `public TransactionType Type => Subcategory.Type;`;
  - reemplaza `public Category Category { get; init; } = null!;` por `public Subcategory Subcategory { get; init; } = null!;`;
  - en `Create`, cambia el parámetro `Category category,` por `Subcategory subcategory,`, borra el bloque `if (category.IsDeleted) { return Result.Fail<Transaction>(CategoryErrors.IsDeleted); }` y, en el inicializador, reemplaza `CategoryId = category.Id,` por `SubcategoryId = subcategory.Id,` y `Category = category,` por `Subcategory = subcategory,`;
  - reemplaza el método `Remove` entero por:

```csharp
    public Result<Transaction> Remove(DateTime removedOnUtc)
    {
        if (Status == TransactionStatus.Paid)
        {
            return Result.Fail<Transaction>(TransactionErrors.AlreadyPaid);
        }

        if (Status == TransactionStatus.Removed)
        {
            return Result.Fail<Transaction>(TransactionErrors.AlreadyRemoved);
        }

        Status = TransactionStatus.Removed;
        RemovedOnUtc = removedOnUtc;

        return this;
    }
```

  - en `UndoPayment`, borra el bloque `if (!CategoryIsAvailableToReverse(PaymentDate!.Value, today)) { return Result.Fail<Transaction>(CategoryErrors.IsUnavailableToReverse); }`;
  - borra el método privado `CategoryIsAvailableToReverse`.

  En `src/Aurora.Coinly.Domain/Budgets/Budget.cs`, en `AssignTransaction`, reemplaza `if (transaction.CategoryId != CategoryId)` por `if (transaction.Subcategory.CategoryId != CategoryId)`.

> Desviación: al quitar de `UndoPayment` el bloque que usaba `PaymentDate!.Value`, la línea `var paymentDate = PaymentDate.Value;` pasa a ser `PaymentDate!.Value` para no introducir un aviso de nulabilidad (CS8629).

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Domain.UnitTests` y `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build` (todo el proyecto: `WalletTests` y `BudgetTests` usan los builders nuevos; sale con 0).
- [x] Commit: `Model categories with subcategories in the domain` con `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`, `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`, `git rm src/Aurora.Coinly.Domain/Categories/CategoryGroup.cs`, `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`, `src/Aurora.Coinly.Domain/Budgets/Budget.cs`, los cinco ficheros de test y este plan.

### Tarea 3: mover una subcategoría a otra categoría

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`
- Test: `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`

- [x] Escribir los tests que fallan. En `CategoryTests.cs`, añade al principio los usings `using Aurora.Coinly.Domain.UnitTests.Methods;` y `using Aurora.Coinly.Domain.UnitTests.Transactions;`, y al final de la clase:

```csharp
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
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Domain.UnitTests`. Fallo esperado: `CS1061` (`Category` no contiene `MoveSubcategory`).
- [x] Implementar. En `Subcategory.cs`, añade debajo de `Rename`:

```csharp
    internal void MoveTo(Category target, DateTime movedOnUtc)
    {
        CategoryId = target.Id;
        Category = target;
        UpdatedOnUtc = movedOnUtc;
    }
```

  En `Category.cs`, añade debajo de `RenameSubcategory`:

```csharp
    public Result<Category> MoveSubcategory(Guid subcategoryId, Category target, DateTime movedOnUtc)
    {
        if (target.Id == Id)
        {
            return Result.Fail<Category>(CategoryErrors.SameCategory);
        }

        if (target.Type != Type)
        {
            return Result.Fail<Category>(CategoryErrors.TypeMismatch);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (target.HasSubcategoryNamed(subcategory.Name, null))
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNameAlreadyExists);
        }

        _subcategories.Remove(subcategory);
        subcategory.MoveTo(target, movedOnUtc);
        target._subcategories.Add(subcategory);

        UpdatedOnUtc = movedOnUtc;
        target.UpdatedOnUtc = movedOnUtc;

        return this;
    }
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Domain.UnitTests` y `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build --filter-class "Aurora.Coinly.Domain.UnitTests.Categories.CategoryTests"` (sale con 0).
- [x] Commit: `Allow moving a subcategory to another category` con `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`, `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs` y este plan.

### Tarea 4: archivar y reactivar categorías y subcategorías

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`, `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`
- Test: `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`, `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs`

- [x] Escribir los tests que fallan. Al final de `CategoryTests`:

```csharp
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
        var result = category.AddSubcategory("Parqueo", CategoryData.UpdatedOnUtc);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.IsArchived);
    }

    [Fact]
    public void RenameSubcategory_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, CategoryData.UpdatedOnUtc);

        // Act
        var result = category.RenameSubcategory(subcategory.Id, "Gasolina", CategoryData.UpdatedOnUtc);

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
```

  Al final de `TransactionTests`:

```csharp
    [Fact]
    public void Create_Should_Fail_WhenSubcategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        var subcategory = category.Subcategories.First();
        category.ArchiveSubcategory(subcategory.Id, DateTime.UtcNow);

        // Act
        var result = TransactionData.CreateTransaction(
            subcategory,
            PaymentMethodData.GetPaymentMethod(),
            DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }

    [Fact]
    public void Create_Should_Fail_WhenCategoryIsArchived()
    {
        // Arrange
        var category = CategoryData.GetCategory();
        category.Archive(DateTime.UtcNow);

        // Act
        var result = TransactionData.CreateTransaction(
            category.Subcategories.First(),
            PaymentMethodData.GetPaymentMethod(),
            DateOnly.FromDateTime(DateTime.UtcNow));

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryIsArchived);
    }
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Domain.UnitTests`. Fallo esperado: `CS1061` (`Archive`, `Reactivate`, `ArchiveSubcategory`, `ReactivateSubcategory`, `IsAvailable` no existen).
- [x] Implementar. En `Subcategory.cs`, añade debajo de `public TransactionType Type => Category.Type;`:

```csharp
    public bool IsAvailable => !IsArchived && !Category.IsArchived;
```

  y debajo de `MoveTo`:

```csharp
    internal void Archive(DateTime archivedOnUtc)
    {
        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;
    }

    internal void Reactivate(DateTime updatedOnUtc)
    {
        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;
    }
```

  En `Category.cs`:
  - al principio de `Update`, de `AddSubcategory` y de `RenameSubcategory`, añade (con el tipo de retorno de cada método: `Result.Fail<Category>` en `Update` y `RenameSubcategory`, `Result.Fail<Subcategory>` en `AddSubcategory`):

```csharp
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }
```

  - en `RenameSubcategory`, después del `if (subcategory is null) { ... }`, añade:

```csharp
        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }
```

  - en `MoveSubcategory`, después del bloque de `TypeMismatch`, añade:

```csharp
        if (IsArchived || target.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }
```

    y después del `if (subcategory is null) { ... }`:

```csharp
        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }
```

  - añade debajo de `MoveSubcategory`:

```csharp
    public Result<Category> Archive(DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        IsArchived = true;
        ArchivedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Category> Reactivate(DateTime updatedOnUtc)
    {
        if (!IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsNotArchived);
        }

        IsArchived = false;
        ArchivedOnUtc = null;
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }

    public Result<Category> ArchiveSubcategory(Guid subcategoryId, DateTime archivedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsArchived);
        }

        subcategory.Archive(archivedOnUtc);
        UpdatedOnUtc = archivedOnUtc;

        return this;
    }

    public Result<Category> ReactivateSubcategory(Guid subcategoryId, DateTime updatedOnUtc)
    {
        if (IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.IsArchived);
        }

        Subcategory? subcategory = FindSubcategory(subcategoryId);
        if (subcategory is null)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryNotFound);
        }

        if (!subcategory.IsArchived)
        {
            return Result.Fail<Category>(CategoryErrors.SubcategoryIsNotArchived);
        }

        subcategory.Reactivate(updatedOnUtc);
        UpdatedOnUtc = updatedOnUtc;

        return this;
    }
```

  En `Transaction.cs`, al principio de `Create`, añade:

```csharp
        if (!subcategory.IsAvailable)
        {
            return Result.Fail<Transaction>(CategoryErrors.SubcategoryIsArchived);
        }
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Domain.UnitTests` y `dotnet test test/Aurora.Coinly.Domain.UnitTests --no-build` (sale con 0).
- [x] Commit: `Archive and reactivate categories and subcategories` con `src/Aurora.Coinly.Domain/Categories/Category.cs`, `src/Aurora.Coinly.Domain/Categories/Subcategory.cs`, `src/Aurora.Coinly.Domain/Transactions/Transaction.cs`, `test/Aurora.Coinly.Domain.UnitTests/Categories/CategoryTests.cs`, `test/Aurora.Coinly.Domain.UnitTests/Transactions/TransactionTests.cs` y este plan.

### Tarea 5: adaptar Application al modelo nuevo

**Skill:** `create-feature`

Cambio mecánico para que Application compile con el modelo nuevo. Sin comportamiento nuevo todavía: la unicidad de nombres (tarea 6), `SubcategoryRequired` (tarea 7), los filtros de la lista (tarea 10) y el desglose final del dashboard (tarea 11) llegan después con su test.

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Abstractions/Validations/IconRuleExtensions.cs`
- Modificar: `src/Aurora.Coinly.Application/Abstractions/Data/ICoinlyDbContext.cs`, `src/Aurora.Coinly.Application/Categories/CategoryModel.cs`, `Categories/Create/CreateCategoryCommand.cs`, `CreateCategoryHandler.cs`, `CreateCategoryValidator.cs`, `Categories/Update/UpdateCategoryCommand.cs`, `UpdateCategoryHandler.cs`, `UpdateCategoryValidator.cs`, `Categories/GetList/GetCategoryListQuery.cs`, `GetCategoryListHandler.cs`, `Categories/GetById/GetCategoryByIdHandler.cs`, `Transactions/CreateExpense/*` (3), `Transactions/CreateIncome/*` (3), `Transactions/TransactionModel.cs`, `Transactions/GetById/GetTransactionByIdHandler.cs`, `Transactions/GetList/GetTransactionListQuery.cs`, `GetTransactionListHandler.cs`, `Transactions/Process/ProcessTransactionPaymentHandler.cs`, `Transactions/Remove/RemoveTransactionHandler.cs`, `Transactions/UndoPayment/UndoTransactionPaymentHandler.cs`, `Budgets/AddTransaction/AddTransactionToBudgetHandler.cs`, `Budgets/RemoveTransaction/RemoveTransactionFromBudgetHandler.cs`, `Budgets/GetById/GetBudgetByIdHandler.cs`, `Budgets/GetList/GetBudgetListHandler.cs`, `Summary/AddTransaction/AddSummaryTransactionHandler.cs`, `Dashboard/DashboardSummaryModel.cs`, `Dashboard/GetSummary/GetDashboardSummaryHandler.cs` (todas bajo `src/Aurora.Coinly.Application/`)
- Borrar: `src/Aurora.Coinly.Application/Categories/Delete/DeleteCategoryCommand.cs`, `src/Aurora.Coinly.Application/Categories/Delete/DeleteCategoryHandler.cs`
- Test: los existentes de `test/Aurora.Coinly.Application.UnitTests`

- [x] Ver el fallo de partida: `dotnet build test/Aurora.Coinly.Application.UnitTests`. Fallo esperado: errores de compilación en Application por `CategoryGroup`, `MaxDaysToReverse`, `IsDeleted`, `Delete`, `Transaction.CategoryId`/`Category` y la firma de `Category.Create`/`Transaction.Remove`.
- [x] `ICoinlyDbContext.cs`: añade `DbSet<Subcategory> Subcategories { get; }` debajo de `DbSet<Category> Categories { get; }`.
- [x] Crea `Abstractions/Validations/IconRuleExtensions.cs`:

```csharp
namespace Aurora.Coinly.Application.Abstractions.Validations;

internal static class IconRuleExtensions
{
    internal static IRuleBuilderOptions<T, string> MustBeValidIcon<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .MaximumLength(Icon.MaxLength)
            .Matches(Icon.Pattern);
}
```

- [x] Reemplaza `Categories/CategoryModel.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories;

public sealed record CategoryModel(
    Guid CategoryId,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    bool IsArchived,
    IReadOnlyCollection<SubcategoryModel> Subcategories);

public sealed record SubcategoryModel(
    Guid SubcategoryId,
    string Name,
    bool IsArchived);

internal static class CategoryModelExtensions
{
    internal static CategoryModel ToModel(this Category category) => new(
        category.Id,
        category.Name,
        category.Type,
        category.Icon,
        category.Color,
        category.Notes,
        category.IsArchived,
        [.. category.Subcategories
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => new SubcategoryModel(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
}
```

- [x] Reemplaza `Categories/Create/CreateCategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Create;

public sealed record CreateCategoryCommand(
    string Name,
    TransactionType Type,
    string Icon,
    string Color,
    string? Notes,
    IReadOnlyCollection<string> Subcategories) : ICommand<Guid>;
```

  `Categories/Create/CreateCategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateCategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        Result<Icon> icon = Icon.Create(request.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail<Guid>(icon.Error);
        }

        Result<Color> color = Color.Create(request.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail<Guid>(color.Error);
        }

        // Create category
        Result<Category> result = Category.Create(
            userContext.UserId,
            request.Name,
            request.Type,
            icon.Value,
            color.Value,
            request.Notes,
            request.Subcategories,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Categories.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

  `Categories/Create/CreateCategoryValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Create;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Category.MaxNameLength);

        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);

        RuleFor(x => x.Subcategories).NotNull();

        RuleForEach(x => x.Subcategories)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);

        RuleFor(x => x.Subcategories)
            .Must(x => x.Distinct(StringComparer.OrdinalIgnoreCase).Count() == x.Count)
            .When(x => x.Subcategories is not null)
            .WithMessage("'{PropertyName}' cannot contain repeated names.");
    }
}
```

- [x] Reemplaza `Categories/Update/UpdateCategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Update;

public sealed record UpdateCategoryCommand(
    Guid Id,
    string Name,
    string Icon,
    string Color,
    string? Notes) : ICommand;
```

  `Categories/Update/UpdateCategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Update;

internal sealed class UpdateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateCategoryCommand>
{
    public async Task<Result> Handle(
        UpdateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        Result<Icon> icon = Icon.Create(request.Icon);
        if (!icon.IsSuccessful)
        {
            return Result.Fail(icon.Error);
        }

        Result<Color> color = Color.Create(request.Color);
        if (!color.IsSuccessful)
        {
            return Result.Fail(color.Error);
        }

        // Update category
        var result = category.Update(
            request.Name,
            icon.Value,
            color.Value,
            request.Notes,
            dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/Update/UpdateCategoryValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Update;

internal sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Category.MaxNameLength);

        RuleFor(x => x.Icon).MustBeValidIcon();

        RuleFor(x => x.Color).MustBeValidColor();

        RuleFor(x => x.Notes).MaximumLength(Category.MaxNotesLength);
    }
}
```

- [x] Borra `Categories/Delete/DeleteCategoryCommand.cs` y `Categories/Delete/DeleteCategoryHandler.cs`.
- [x] Reemplaza `Categories/GetList/GetCategoryListQuery.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.GetList;

public sealed record GetCategoryListQuery(bool ShowArchived) : IQuery<IReadOnlyCollection<CategoryModel>>;
```

  En `GetCategoryListHandler.cs`, reemplaza la construcción de la consulta y el filtro por:

```csharp
        // Get categories
        var query = dbContext
            .Categories
            .Include(x => x.Subcategories)
            .Where(x => x.UserId == userContext.UserId)
            .AsNoTracking()
            .AsQueryable();

        if (!request.ShowArchived)
        {
            query = query.Where(x => !x.IsArchived);
        }
```

- [x] En `Categories/GetById/GetCategoryByIdHandler.cs`, reemplaza `.Categories` por `.Categories` seguido de `.Include(x => x.Subcategories)` (la consulta queda `dbContext.Categories.Include(x => x.Subcategories).SingleOrDefaultAsync(...)`).
- [x] Transacciones, alta de gastos. En `Transactions/CreateExpense/CreateExpenseTransactionCommand.cs`, reemplaza `Guid CategoryId,` por `Guid SubcategoryId,`. En `CreateExpenseTransactionValidator.cs`, reemplaza `RuleFor(x => x.CategoryId).NotEmpty();` por `RuleFor(x => x.SubcategoryId).NotEmpty();`. En `CreateExpenseTransactionHandler.cs`, reemplaza el bloque `// Get category` (desde `Category? category = ...` hasta el `if (category.Type is not TransactionType.Expense) { ... }` incluido) por:

```csharp
        // Get subcategory
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == request.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);

        if (subcategory is null)
        {
            return Result.Fail<Guid>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.Type is not TransactionType.Expense)
        {
            return Result.Fail<Guid>(CategoryErrors.InvalidType);
        }
```

  y en la llamada a `Transaction.Create`, reemplaza el argumento `category,` por `subcategory,`.
- [x] Transacciones, alta de ingresos: los mismos cambios en `Transactions/CreateIncome/CreateIncomeTransactionCommand.cs`, `CreateIncomeTransactionValidator.cs` y `CreateIncomeTransactionHandler.cs`, con `TransactionType.Income` en la comprobación de tipo:

```csharp
        // Get subcategory
        Subcategory? subcategory = await dbContext
            .Subcategories
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == request.SubcategoryId && x.Category.UserId == userContext.UserId, cancellationToken);

        if (subcategory is null)
        {
            return Result.Fail<Guid>(CategoryErrors.SubcategoryNotFound);
        }

        if (subcategory.Type is not TransactionType.Income)
        {
            return Result.Fail<Guid>(CategoryErrors.InvalidType);
        }
```

- [x] En `Transactions/TransactionModel.cs`, reemplaza el record `TransactionCategoryModel` por:

```csharp
public sealed record TransactionCategoryModel(
    Guid CategoryId,
    string CategoryName,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);
```

- [x] En `Transactions/GetById/GetTransactionByIdHandler.cs` y en `Transactions/GetList/GetTransactionListHandler.cs`:
  - borra la línea `.Include(x => x.Category)` (la proyección no la necesita);
  - en el `new TransactionModel(...)`, reemplaza el argumento `x.Type,` por `x.Subcategory.Category.Type,`;
  - reemplaza el `new TransactionCategoryModel(...)` por:

```csharp
                new TransactionCategoryModel(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value),
```

- [x] Reemplaza `Transactions/GetList/GetTransactionListQuery.cs`:

```csharp
namespace Aurora.Coinly.Application.Transactions.GetList;

public sealed record GetTransactionListQuery(
    DateOnly DateFrom,
    DateOnly DateTo,
    TransactionStatus? Status,
    Guid? CategoryId,
    Guid? SubcategoryId,
    Guid? PaymentMethodId,
    DisplayDateType DisplayDateType) : IQuery<IReadOnlyCollection<TransactionModel>>;
```

  y en `GetTransactionListHandler.cs` reemplaza el filtro por categoría por:

```csharp
        if (request.CategoryId is not null)
        {
            query = query.Where(x => x.Subcategory.CategoryId == request.CategoryId.Value);
        }

        if (request.SubcategoryId is not null)
        {
            query = query.Where(x => x.SubcategoryId == request.SubcategoryId.Value);
        }
```

- [x] En `Transactions/Process/ProcessTransactionPaymentHandler.cs` y `Transactions/UndoPayment/UndoTransactionPaymentHandler.cs`, reemplaza `.Include(x => x.Category)` por:

```csharp
                .Include(x => x.Subcategory)
                .ThenInclude(x => x.Category)
```

- [x] En `Transactions/Remove/RemoveTransactionHandler.cs`, borra la línea `.Include(x => x.Category)` y reemplaza `transaction.Remove(dateTimeService.UtcNow, dateTimeService.Today)` por `transaction.Remove(dateTimeService.UtcNow)`.
- [x] En `Budgets/AddTransaction/AddTransactionToBudgetHandler.cs` y `Budgets/RemoveTransaction/RemoveTransactionFromBudgetHandler.cs`:
  - en la carga de la transacción, añade `.Include(x => x.Subcategory)` entre `.Transactions` y `.SingleOrDefaultAsync(...)`;
  - en la búsqueda del presupuesto, reemplaza `x.CategoryId == transaction.CategoryId` por `x.CategoryId == transaction.Subcategory.CategoryId`.
- [x] En `Budgets/GetById/GetBudgetByIdHandler.cs` y `Budgets/GetList/GetBudgetListHandler.cs`, reemplaza `.Include(x => x.Category)` por:

```csharp
            .Include(x => x.Category)
            .ThenInclude(x => x.Subcategories)
```

- [x] En `Summary/AddTransaction/AddSummaryTransactionHandler.cs`, reemplaza `.Include(x => x.Category)` por:

```csharp
            .Include(x => x.Subcategory)
            .ThenInclude(x => x.Category)
```

- [x] En `Dashboard/DashboardSummaryModel.cs`:
  - borra el parámetro `List<CategoryGroupExpense> ExpensesByGroup,` de `DashboardSummaryModel` y el record `CategoryGroupExpense` entero;
  - reemplaza el record `DashboardTransactionCategoryModel` por:

```csharp
public sealed record DashboardTransactionCategoryModel(
    Guid CategoryId,
    string Name,
    Guid SubcategoryId,
    string SubcategoryName,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TransactionType Type,
    string Icon,
    string Color);
```

- [x] En `Dashboard/GetSummary/GetDashboardSummaryHandler.cs`:
  - borra las líneas `// Get expenses by group for the current month` y `var groupExpensesTask = GetExpensesByGroup(...);`, la línea `groupExpensesTask,` de `Task.WhenAll` y la línea `await groupExpensesTask,` del constructor de `DashboardSummaryModel`;
  - borra el método `GetExpensesByGroup` entero;
  - en `GetExpensesByCategory`, reemplaza `.Include(x => x.Category)` por `.Include(x => x.Subcategory).ThenInclude(x => x.Category)`, `x.Category.Type == TransactionType.Expense` por `x.Subcategory.Category.Type == TransactionType.Expense` y `.GroupBy(x => x.Category.Name)` por `.GroupBy(x => x.Subcategory.Category.Name)`;
  - en `GetRecentTransactions` y `GetUpcomingPendingPayments`, borra `.Include(x => x.Category)`, reemplaza el argumento `x.Type,` por `x.Subcategory.Category.Type,` y el `new DashboardTransactionCategoryModel(...)` por:

```csharp
                new DashboardTransactionCategoryModel(
                    x.Subcategory.Category.Id,
                    x.Subcategory.Category.Name,
                    x.Subcategory.Id,
                    x.Subcategory.Name,
                    x.Subcategory.Category.Type,
                    x.Subcategory.Category.Icon.Value,
                    x.Subcategory.Category.Color.Value)))
```

> Desviación: `CreateCategoryValidator` y `UpdateCategoryValidator` conservan `using Aurora.Coinly.Application.Abstractions.Validations;`, que el código del plan omitía y que hace falta para `MustBeValidIcon`/`MustBeValidColor`.

- [x] Verlo compilar y pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` (0 errores) y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build` (sale con 0). Comprueba que no queda nada del modelo viejo: `grep -rnE "CategoryGroup|MaxDaysToReverse|IsUnavailableToReverse|x\.Category\.Type|transaction\.CategoryId" src/Aurora.Coinly.Application` no devuelve nada.
- [x] Commit: `Adapt Application to the category and subcategory model` con cada fichero modificado y creado de la lista, `git rm` de los dos ficheros de `Categories/Delete/` y este plan.

### Tarea 6: nombres de categoría únicos por tipo

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs`, `src/Aurora.Coinly.Application/Categories/Update/UpdateCategoryHandler.cs`, `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`
- Crear: `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs`

- [x] Escribir el test que falla. Añade a `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`:

```csharp
global using Aurora.Coinly.Application.UnitTests.Abstractions;
global using Aurora.Coinly.Domain.Categories;
global using Aurora.Coinly.Domain.Shared;
global using Aurora.Coinly.Domain.Transactions;
```

  Crea `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs`:

```csharp
namespace Aurora.Coinly.Application.UnitTests.Categories;

internal static class CategoryCommandData
{
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly DateTime UtcNow = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);
    public static readonly DateOnly Today = new(2026, 3, 15);
    public const string IconValue = "car";
    public const string ColorValue = "#000000";

    public static Category GetCategory(
        Guid userId,
        string name,
        TransactionType type = TransactionType.Expense,
        params string[] subcategoryNames) => Category.Create(
            userId,
            name,
            type,
            Icon.Create(IconValue).Value,
            Color.Create(ColorValue).Value,
            null,
            subcategoryNames,
            UtcNow).Value;
}
```

  Crea `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Categories.Create;

namespace Aurora.Coinly.Application.UnitTests.Categories.Create;

public sealed class CreateCategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateCategoryHandler _handler;

    public CreateCategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new CreateCategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_CreateCategoryWithSubcategories_When_NameIsNew()
    {
        // Arrange
        _dbContext.Seed(c => c.Categories);
        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, ["Combustible", "Peajes"]);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        _dbContext.Categories.Received(1).Add(Arg.Is<Category>(x =>
            x.Id == result.Value &&
            x.Name == "Transporte" &&
            x.Subcategories.Count == 2));
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNameAlreadyExistsError_When_CategoryOfSameTypeHasName()
    {
        // Arrange
        Category existing = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
        _dbContext.Seed(c => c.Categories, existing);
        var command = new CreateCategoryCommand("transporte", TransactionType.Expense, "car", "#000000", null, []);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NameAlreadyExists);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_CreateCategory_When_SameNameBelongsToOtherTypeOrOtherUser()
    {
        // Arrange
        Category incomeCategory = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Income);
        Category otherUserCategory = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte");
        _dbContext.Seed(c => c.Categories, incomeCategory, otherUserCategory);
        var command = new CreateCategoryCommand("Transporte", TransactionType.Expense, "car", "#000000", null, []);

        // Act
        Result<Guid> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.Create.CreateCategoryHandlerTests"`. Fallo esperado: `Should_ReturnNameAlreadyExistsError_When_CategoryOfSameTypeHasName` falla (devuelve éxito).
- [x] Implementar. En `CreateCategoryHandler.cs`, al principio de `Handle`, antes de crear el icono:

```csharp
        // Check that no category of the same type has the name
        List<string> names = await dbContext
            .Categories
            .Where(x => x.UserId == userContext.UserId && x.Type == request.Type)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        if (names.Exists(x => string.Equals(x, request.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail<Guid>(CategoryErrors.NameAlreadyExists);
        }
```

  En `UpdateCategoryHandler.cs`, después del `if (category is null) { ... }`:

```csharp
        // Check that no other category of the same type has the name
        List<string> names = await dbContext
            .Categories
            .Where(x => x.UserId == userContext.UserId && x.Type == category.Type && x.Id != category.Id)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        if (names.Exists(x => string.Equals(x, request.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail(CategoryErrors.NameAlreadyExists);
        }
```

  (`UpdateCategoryHandler` consulta `Categories` dos veces, y `MockDbSetHelper` devuelve el mismo enumerador en cada llamada: no se testea aquí y se verifica a mano en la tarea 13.)
- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.Create.CreateCategoryHandlerTests"` (sale con 0).
- [x] Commit: `Reject duplicate category names per type` con `src/Aurora.Coinly.Application/Categories/Create/CreateCategoryHandler.cs`, `src/Aurora.Coinly.Application/Categories/Update/UpdateCategoryHandler.cs`, `test/Aurora.Coinly.Application.UnitTests/GlobalUsings.cs`, `test/Aurora.Coinly.Application.UnitTests/Categories/CategoryCommandData.cs`, `test/Aurora.Coinly.Application.UnitTests/Categories/Create/CreateCategoryHandlerTests.cs` y este plan.

### Tarea 7: exigir una subcategoría al registrar una transacción

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Transactions/CreateExpense/CreateExpenseTransactionHandler.cs`, `src/Aurora.Coinly.Application/Transactions/CreateIncome/CreateIncomeTransactionHandler.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Application.UnitTests/Transactions/CreateExpense/CreateExpenseTransactionHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Transactions.CreateExpense;
using Aurora.Coinly.Application.UnitTests.Categories;

namespace Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense;

public sealed class CreateExpenseTransactionHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly CreateExpenseTransactionHandler _handler;

    public CreateExpenseTransactionHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dateTimeService.Today.Returns(CategoryCommandData.Today);
        _handler = new CreateExpenseTransactionHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryRequiredError_When_IdBelongsToCategory()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryRequired);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_IdBelongsToCategoryOfOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnSubcategoryNotFoundError_When_SubcategoryBelongsToOtherUser()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte", TransactionType.Expense, "Combustible");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.SubcategoryNotFound);
    }

    [Fact]
    public async Task Should_ReturnInvalidTypeError_When_SubcategoryIsIncome()
    {
        // Arrange
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        SeedCategories(category);

        // Act
        Result<Guid> result = await _handler.Handle(GetCommand(category.Subcategories.First().Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.InvalidType);
    }

    private static CreateExpenseTransactionCommand GetCommand(Guid subcategoryId) => new(
        subcategoryId,
        Guid.NewGuid(),
        "Gasolina",
        CategoryCommandData.Today,
        "USD",
        25m,
        null,
        false,
        null);

    private void SeedCategories(params Category[] categories)
    {
        _dbContext.Seed(c => c.Categories, categories);
        _dbContext.Seed(c => c.Subcategories, categories.SelectMany(x => x.Subcategories));
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense.CreateExpenseTransactionHandlerTests"`. Fallo esperado: `Should_ReturnSubcategoryRequiredError_When_IdBelongsToCategory` recibe `SubcategoryNotFound`.
- [x] Implementar. En `CreateExpenseTransactionHandler.cs` y en `CreateIncomeTransactionHandler.cs`, reemplaza el bloque `if (subcategory is null) { return Result.Fail<Guid>(CategoryErrors.SubcategoryNotFound); }` por:

```csharp
        if (subcategory is null)
        {
            bool isCategory = await dbContext
                .Categories
                .AnyAsync(x => x.Id == request.SubcategoryId && x.UserId == userContext.UserId, cancellationToken);

            return Result.Fail<Guid>(isCategory ? CategoryErrors.SubcategoryRequired : CategoryErrors.SubcategoryNotFound);
        }
```

- [x] Verlo pasar: el mismo `dotnet build` y `dotnet test ... --filter-class "Aurora.Coinly.Application.UnitTests.Transactions.CreateExpense.CreateExpenseTransactionHandlerTests"` (sale con 0).
- [x] Commit: `Require a subcategory when registering a transaction` con los dos handlers, el fichero de test y este plan.

### Tarea 8: crear, renombrar y mover subcategorías

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Categories/CreateSubcategory/CreateSubcategoryCommand.cs`, `CreateSubcategoryHandler.cs`, `CreateSubcategoryValidator.cs`; `src/Aurora.Coinly.Application/Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs`, `UpdateSubcategoryHandler.cs`, `UpdateSubcategoryValidator.cs`; `src/Aurora.Coinly.Application/Categories/MoveSubcategory/MoveSubcategoryCommand.cs`, `MoveSubcategoryHandler.cs`, `MoveSubcategoryValidator.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/MoveSubcategory/MoveSubcategoryHandlerTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Application.UnitTests/Categories/MoveSubcategory/MoveSubcategoryHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Categories.MoveSubcategory;

namespace Aurora.Coinly.Application.UnitTests.Categories.MoveSubcategory;

public sealed class MoveSubcategoryHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly MoveSubcategoryHandler _handler;

    public MoveSubcategoryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _handler = new MoveSubcategoryHandler(_dbContext, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_MoveSubcategory_When_TargetCategoryIsValid()
    {
        // Arrange
        Category source = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category target = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = source.Subcategories.Single(x => x.Name == "Peajes");
        _dbContext.Seed(c => c.Categories, source, target);

        // Act
        Result result = await _handler.Handle(new MoveSubcategoryCommand(source.Id, tolls.Id, target.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        target.Subcategories.Should().Contain(tolls);
        source.Subcategories.Should().NotContain(tolls);
        await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_ReturnNotFoundError_When_TargetCategoryBelongsToOtherUser()
    {
        // Arrange
        Category source = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category target = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = source.Subcategories.Single(x => x.Name == "Peajes");
        _dbContext.Seed(c => c.Categories, source, target);

        // Act
        Result result = await _handler.Handle(new MoveSubcategoryCommand(source.Id, tolls.Id, target.Id), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(CategoryErrors.NotFound);
        source.Subcategories.Should().Contain(tolls);
        await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests`. Fallo esperado: `CS0246` (no existen `MoveSubcategoryCommand` ni `MoveSubcategoryHandler`).
- [x] Implementar. `Categories/CreateSubcategory/CreateSubcategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

public sealed record CreateSubcategoryCommand(
    Guid CategoryId,
    string Name) : ICommand<Guid>;
```

  `Categories/CreateSubcategory/CreateSubcategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

internal sealed class CreateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<CreateSubcategoryCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail<Guid>(CategoryErrors.NotFound);
        }

        // Add subcategory
        Result<Subcategory> result = category.AddSubcategory(request.Name, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail<Guid>(result.Error);
        }

        dbContext.Subcategories.Add(result.Value);

        await dbContext.SaveChangesAsync(cancellationToken);

        return result.Value.Id;
    }
}
```

  `Categories/CreateSubcategory/CreateSubcategoryValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.CreateSubcategory;

internal sealed class CreateSubcategoryValidator : AbstractValidator<CreateSubcategoryCommand>
{
    public CreateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);
    }
}
```

  `Categories/UpdateSubcategory/UpdateSubcategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

public sealed record UpdateSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId,
    string Name) : ICommand;
```

  `Categories/UpdateSubcategory/UpdateSubcategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<UpdateSubcategoryCommand>
{
    public async Task<Result> Handle(
        UpdateSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Rename subcategory
        var result = category.RenameSubcategory(request.SubcategoryId, request.Name, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/UpdateSubcategory/UpdateSubcategoryValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.UpdateSubcategory;

internal sealed class UpdateSubcategoryValidator : AbstractValidator<UpdateSubcategoryCommand>
{
    public UpdateSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(Subcategory.MaxNameLength);
    }
}
```

  `Categories/MoveSubcategory/MoveSubcategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

public sealed record MoveSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId,
    Guid TargetCategoryId) : ICommand;
```

  `Categories/MoveSubcategory/MoveSubcategoryHandler.cs` (las dos categorías en una sola consulta):

```csharp
namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

internal sealed class MoveSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<MoveSubcategoryCommand>
{
    public async Task<Result> Handle(
        MoveSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get source and target categories
        List<Category> categories = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .Where(x =>
                x.UserId == userContext.UserId &&
                (x.Id == request.CategoryId || x.Id == request.TargetCategoryId))
            .ToListAsync(cancellationToken);

        Category? source = categories.Find(x => x.Id == request.CategoryId);
        Category? target = categories.Find(x => x.Id == request.TargetCategoryId);

        if (source is null || target is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Move subcategory
        var result = source.MoveSubcategory(request.SubcategoryId, target, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/MoveSubcategory/MoveSubcategoryValidator.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.MoveSubcategory;

internal sealed class MoveSubcategoryValidator : AbstractValidator<MoveSubcategoryCommand>
{
    public MoveSubcategoryValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();

        RuleFor(x => x.SubcategoryId).NotEmpty();

        RuleFor(x => x.TargetCategoryId).NotEmpty();
    }
}
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.MoveSubcategory.MoveSubcategoryHandlerTests"` (sale con 0).
- [x] Commit: `Add use cases to create, rename and move subcategories` con los nueve ficheros de Application, el fichero de test y este plan.

### Tarea 9: archivar y reactivar categorías y subcategorías

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Categories/Archive/ArchiveCategoryCommand.cs`, `ArchiveCategoryHandler.cs`; `src/Aurora.Coinly.Application/Categories/Reactivate/ReactivateCategoryCommand.cs`, `ReactivateCategoryHandler.cs`; `src/Aurora.Coinly.Application/Categories/ArchiveSubcategory/ArchiveSubcategoryCommand.cs`, `ArchiveSubcategoryHandler.cs`; `src/Aurora.Coinly.Application/Categories/ReactivateSubcategory/ReactivateSubcategoryCommand.cs`, `ReactivateSubcategoryHandler.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Application.UnitTests/Categories/Archive/ArchiveCategoryHandlerTests.cs`:

```csharp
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
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests`. Fallo esperado: `CS0246` (no existen `ArchiveCategoryCommand` ni `ArchiveCategoryHandler`).
- [x] Implementar. `Categories/Archive/ArchiveCategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Archive;

public sealed record ArchiveCategoryCommand(Guid Id) : ICommand;
```

  `Categories/Archive/ArchiveCategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Archive;

internal sealed class ArchiveCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveCategoryCommand>
{
    public async Task<Result> Handle(
        ArchiveCategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Archive category
        var result = category.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/Reactivate/ReactivateCategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Reactivate;

public sealed record ReactivateCategoryCommand(Guid Id) : ICommand;
```

  `Categories/Reactivate/ReactivateCategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.Reactivate;

internal sealed class ReactivateCategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivateCategoryCommand>
{
    public async Task<Result> Handle(
        ReactivateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Reactivate category
        var result = category.Reactivate(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/ArchiveSubcategory/ArchiveSubcategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.ArchiveSubcategory;

public sealed record ArchiveSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId) : ICommand;
```

  `Categories/ArchiveSubcategory/ArchiveSubcategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.ArchiveSubcategory;

internal sealed class ArchiveSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchiveSubcategoryCommand>
{
    public async Task<Result> Handle(
        ArchiveSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Archive subcategory
        var result = category.ArchiveSubcategory(request.SubcategoryId, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

  `Categories/ReactivateSubcategory/ReactivateSubcategoryCommand.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.ReactivateSubcategory;

public sealed record ReactivateSubcategoryCommand(
    Guid CategoryId,
    Guid SubcategoryId) : ICommand;
```

  `Categories/ReactivateSubcategory/ReactivateSubcategoryHandler.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.ReactivateSubcategory;

internal sealed class ReactivateSubcategoryHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ReactivateSubcategoryCommand>
{
    public async Task<Result> Handle(
        ReactivateSubcategoryCommand request,
        CancellationToken cancellationToken)
    {
        // Get category
        Category? category = await dbContext
            .Categories
            .Include(x => x.Subcategories)
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId && x.UserId == userContext.UserId, cancellationToken);

        if (category is null)
        {
            return Result.Fail(CategoryErrors.NotFound);
        }

        // Reactivate subcategory
        var result = category.ReactivateSubcategory(request.SubcategoryId, dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.Archive.ArchiveCategoryHandlerTests"` (sale con 0).
- [x] Commit: `Add use cases to archive and reactivate categories and subcategories` con los ocho ficheros de Application, el fichero de test y este plan.

### Tarea 10: filtrar categorías por tipo y por archivado

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListQuery.cs`, `src/Aurora.Coinly.Application/Categories/GetList/GetCategoryListHandler.cs`, `src/Aurora.Coinly.Application/Categories/CategoryModel.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Application.UnitTests/Categories/GetList/GetCategoryListHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Categories;
using Aurora.Coinly.Application.Categories.GetList;

namespace Aurora.Coinly.Application.UnitTests.Categories.GetList;

public sealed class GetCategoryListHandlerTests
{
    private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly GetCategoryListHandler _handler;

    public GetCategoryListHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _handler = new GetCategoryListHandler(_dbContext, _userContext);
    }

    [Fact]
    public async Task Should_HideArchivedCategoriesAndSubcategories_When_ArchivedAreNotRequested()
    {
        // Arrange
        SeedTransportAndLeisure();

        // Act
        Result<IReadOnlyCollection<CategoryModel>> result = await _handler.Handle(new GetCategoryListQuery(null, false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategoryModel transport = result.Value.Should().ContainSingle().Subject;
        transport.Name.Should().Be("Transporte");
        transport.Subcategories.Select(x => x.Name).Should().Equal("Combustible");
    }

    [Fact]
    public async Task Should_ReturnEffectiveArchivedState_When_ArchivedAreRequested()
    {
        // Arrange
        SeedTransportAndLeisure();

        // Act
        Result<IReadOnlyCollection<CategoryModel>> result = await _handler.Handle(new GetCategoryListQuery(null, true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().HaveCount(2);

        CategoryModel leisure = result.Value.Single(x => x.Name == "Ocio");
        leisure.IsArchived.Should().BeTrue();
        leisure.Subcategories.Should().ContainSingle(x => x.Name == "Cine" && x.IsArchived);

        CategoryModel transport = result.Value.Single(x => x.Name == "Transporte");
        transport.IsArchived.Should().BeFalse();
        transport.Subcategories.Single(x => x.Name == "Combustible").IsArchived.Should().BeFalse();
        transport.Subcategories.Single(x => x.Name == "Peajes").IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnOnlyCategoriesOfType_When_TypeIsRequested()
    {
        // Arrange
        Category transport = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        Category salary = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Salario", TransactionType.Income, "Sueldo");
        _dbContext.Seed(c => c.Categories, transport, salary);

        // Act
        Result<IReadOnlyCollection<CategoryModel>> result = await _handler.Handle(new GetCategoryListQuery(TransactionType.Income, false), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Name.Should().Be("Salario");
    }

    [Fact]
    public async Task Should_ExcludeCategoriesOfOtherUsers()
    {
        // Arrange
        Category own = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible");
        Category other = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Ocio", TransactionType.Expense, "Cine");
        _dbContext.Seed(c => c.Categories, own, other);

        // Act
        Result<IReadOnlyCollection<CategoryModel>> result = await _handler.Handle(new GetCategoryListQuery(null, true), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.Should().ContainSingle().Which.Name.Should().Be("Transporte");
    }

    private void SeedTransportAndLeisure()
    {
        Category transport = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte", TransactionType.Expense, "Combustible", "Peajes");
        transport.ArchiveSubcategory(transport.Subcategories.Single(x => x.Name == "Peajes").Id, CategoryCommandData.UtcNow);

        Category leisure = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Ocio", TransactionType.Expense, "Cine");
        leisure.Archive(CategoryCommandData.UtcNow);

        _dbContext.Seed(c => c.Categories, transport, leisure);
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests`. Fallo esperado: `CS1729` (`GetCategoryListQuery` no tiene constructor de dos argumentos).
- [x] Implementar. Reemplaza `Categories/GetList/GetCategoryListQuery.cs`:

```csharp
namespace Aurora.Coinly.Application.Categories.GetList;

public sealed record GetCategoryListQuery(
    TransactionType? Type,
    bool ShowArchived) : IQuery<IReadOnlyCollection<CategoryModel>>;
```

  En `GetCategoryListHandler.cs`, añade después del filtro de `ShowArchived`:

```csharp
        if (request.Type is not null)
        {
            query = query.Where(x => x.Type == request.Type.Value);
        }
```

  y reemplaza `return categories.Select(x => x.ToModel()).ToList();` por `return categories.Select(x => x.ToModel(request.ShowArchived)).ToList();`.

  En `Categories/CategoryModel.cs`, reemplaza `CategoryModelExtensions` por:

```csharp
internal static class CategoryModelExtensions
{
    internal static CategoryModel ToModel(this Category category, bool includeArchived = true) => new(
        category.Id,
        category.Name,
        category.Type,
        category.Icon,
        category.Color,
        category.Notes,
        category.IsArchived,
        [.. category.Subcategories
            .Where(x => includeArchived || !x.IsArchived)
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => new SubcategoryModel(x.Id, x.Name, x.IsArchived || category.IsArchived))]);
}
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.GetList.GetCategoryListHandlerTests"` (sale con 0).
- [x] Commit: `Filter categories by type and archived state` con los tres ficheros de Application, el fichero de test y este plan.

### Tarea 11: desglose del gasto del mes por categoría y subcategoría

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Dashboard/DashboardSummaryModel.cs`, `src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs`

- [x] Escribir el test que falla, `test/Aurora.Coinly.Application.UnitTests/Dashboard/GetSummary/GetDashboardSummaryHandlerTests.cs`:

```csharp
using Aurora.Coinly.Application.Dashboard;
using Aurora.Coinly.Application.Dashboard.GetSummary;
using Aurora.Coinly.Application.UnitTests.Categories;

namespace Aurora.Coinly.Application.UnitTests.Dashboard.GetSummary;

public sealed class GetDashboardSummaryHandlerTests
{
    private readonly ICoinlyDbContextFactory _dbContextFactory = Substitute.For<ICoinlyDbContextFactory>();
    private readonly IUserContext _userContext = Substitute.For<IUserContext>();
    private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
    private readonly List<Transaction> _transactions = [];
    private readonly List<Subcategory> _subcategories = [];
    private readonly GetDashboardSummaryHandler _handler;

    public GetDashboardSummaryHandlerTests()
    {
        _userContext.UserId.Returns(CategoryCommandData.UserId);
        _dateTimeService.Today.Returns(CategoryCommandData.Today);
        _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
        _dbContextFactory
            .CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(CreateDbContext()));
        _handler = new GetDashboardSummaryHandler(_dbContextFactory, _userContext, _dateTimeService);
    }

    [Fact]
    public async Task Should_GroupExpensesByCategoryAndSubcategory_When_MonthHasExpenses()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Combustible", "Peajes");
        Category food = AddCategory("Alimentación", TransactionType.Expense, "Supermercado");
        AddTransaction(Subcategory(transport, "Combustible"), 30m);
        AddTransaction(Subcategory(transport, "Peajes"), 10m);
        AddTransaction(Subcategory(food, "Supermercado"), 50m);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        List<CategoryExpense> expenses = result.Value.ExpensesByCategory;
        expenses.Select(x => x.Name).Should().Equal("Alimentación", "Transporte");

        CategoryExpense transportExpense = expenses[1];
        transportExpense.CategoryId.Should().Be(transport.Id);
        transportExpense.Icon.Should().Be(CategoryCommandData.IconValue);
        transportExpense.Color.Should().Be(CategoryCommandData.ColorValue);
        transportExpense.Amount.Should().Be(40m);
        transportExpense.Subcategories.Select(x => (x.Name, x.Amount)).Should().Equal(("Combustible", 30m), ("Peajes", 10m));
    }

    [Fact]
    public async Task Should_GroupRemainderInOthers_When_MonthHasMoreThanTenCategories()
    {
        // Arrange
        for (int i = 1; i <= 11; i++)
        {
            Category category = AddCategory($"Categoría {i:00}", TransactionType.Expense, "General");
            AddTransaction(category.Subcategories.First(), i);
        }

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        List<CategoryExpense> expenses = result.Value.ExpensesByCategory;
        expenses.Should().HaveCount(10);
        CategoryExpense others = expenses[^1];
        others.CategoryId.Should().BeNull();
        others.Name.Should().Be("Others");
        others.Amount.Should().Be(3m);
        others.Subcategories.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_CountExpensesUnderNewCategory_When_SubcategoryWasMoved()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Peajes");
        Category vehicle = AddCategory("Vehículo", TransactionType.Expense, "Mantenimiento");
        Subcategory tolls = Subcategory(transport, "Peajes");
        AddTransaction(tolls, 10m);
        transport.MoveSubcategory(tolls.Id, vehicle, CategoryCommandData.UtcNow);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategoryExpense expense = result.Value.ExpensesByCategory.Should().ContainSingle().Subject;
        expense.CategoryId.Should().Be(vehicle.Id);
        expense.Subcategories.Should().ContainSingle(x => x.Name == "Peajes" && x.Amount == 10m);
    }

    [Fact]
    public async Task Should_CountExpenses_When_SubcategoryIsArchived()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Peajes");
        Subcategory tolls = Subcategory(transport, "Peajes");
        AddTransaction(tolls, 10m);
        transport.ArchiveSubcategory(tolls.Id, CategoryCommandData.UtcNow);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        result.Value.ExpensesByCategory.Should().ContainSingle().Which.Amount.Should().Be(10m);
    }

    [Fact]
    public async Task Should_ExcludeRemovedExpensesAndIncome_When_MonthHasThem()
    {
        // Arrange
        Category transport = AddCategory("Transporte", TransactionType.Expense, "Combustible");
        Category salary = AddCategory("Salario", TransactionType.Income, "Sueldo");
        AddTransaction(Subcategory(transport, "Combustible"), 10m);
        Transaction removed = AddTransaction(Subcategory(transport, "Combustible"), 20m);
        removed.Remove(CategoryCommandData.UtcNow);
        AddTransaction(Subcategory(salary, "Sueldo"), 100m);

        // Act
        Result<DashboardSummaryModel> result = await _handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeTrue();
        CategoryExpense expense = result.Value.ExpensesByCategory.Should().ContainSingle().Subject;
        expense.Name.Should().Be("Transporte");
        expense.Amount.Should().Be(10m);
    }

    private ICoinlyDbContext CreateDbContext()
    {
        ICoinlyDbContext dbContext = Substitute.For<ICoinlyDbContext>();
        dbContext.Seed(c => c.Transactions, _transactions);
        dbContext.Seed(c => c.Subcategories, _subcategories);
        dbContext.Seed(c => c.MonthlySummaries);
        dbContext.Seed(c => c.Wallets);

        return dbContext;
    }

    private Category AddCategory(string name, TransactionType type, params string[] subcategoryNames)
    {
        Category category = CategoryCommandData.GetCategory(CategoryCommandData.UserId, name, type, subcategoryNames);
        _subcategories.AddRange(category.Subcategories);

        return category;
    }

    private static Subcategory Subcategory(Category category, string name) =>
        category.Subcategories.Single(x => x.Name == name);

    private Transaction AddTransaction(Subcategory subcategory, decimal amount)
    {
        Transaction transaction = Transaction.Create(
            CategoryCommandData.UserId,
            "Movement",
            subcategory,
            CategoryCommandData.Today,
            CategoryCommandData.Today,
            new Money(amount, Currency.Usd),
            null,
            null,
            CategoryCommandData.UtcNow).Value;

        _transactions.Add(transaction);

        return transaction;
    }
}
```

- [x] Verlo fallar: `dotnet build test/Aurora.Coinly.Application.UnitTests`. Fallo esperado: `CS1061` (`CategoryExpense` no contiene `CategoryId`, `Name`, `Icon`, `Color` ni `Subcategories`).
- [x] Implementar. En `Dashboard/DashboardSummaryModel.cs`, reemplaza el record `CategoryExpense` por:

```csharp
public sealed record CategoryExpense(
    Guid? CategoryId,
    string Name,
    string? Icon,
    string? Color,
    decimal Amount,
    IReadOnlyCollection<SubcategoryExpense> Subcategories);

public sealed record SubcategoryExpense(
    Guid SubcategoryId,
    string Name,
    decimal Amount);
```

  En `Dashboard/GetSummary/GetDashboardSummaryHandler.cs`, añade la constante `private const string OthersName = "Others";` debajo de `MaxNumberOfTransactions` y reemplaza el método `GetExpensesByCategory` entero por:

```csharp
    private async Task<List<CategoryExpense>> GetExpensesByCategory(int year, int month, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Sum the month's expenses per subcategory in the database
        var subcategoryAmounts = await dbContext
            .Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.Status != TransactionStatus.Removed &&
                x.Subcategory.Category.Type == TransactionType.Expense &&
                x.TransactionDate.Year == year &&
                x.TransactionDate.Month == month)
            .GroupBy(x => x.SubcategoryId)
            .Select(g => new
            {
                SubcategoryId = g.Key,
                Amount = g.Sum(x => x.Amount.Amount)
            })
            .ToListAsync(cancellationToken);

        if (subcategoryAmounts.Count == 0)
        {
            return [];
        }

        // Read the current category of each subcategory (a moved subcategory counts under its new category)
        List<Guid> subcategoryIds = [.. subcategoryAmounts.Select(x => x.SubcategoryId)];

        List<Subcategory> subcategories = await dbContext
            .Subcategories
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => subcategoryIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        Dictionary<Guid, decimal> amounts = subcategoryAmounts.ToDictionary(x => x.SubcategoryId, x => x.Amount);

        List<CategoryExpense> categories = [.. subcategories
            .GroupBy(x => x.CategoryId)
            .Select(g =>
            {
                Category category = g.First().Category;

                List<SubcategoryExpense> subcategoryExpenses = [.. g
                    .Select(x => new SubcategoryExpense(x.Id, x.Name, amounts[x.Id]))
                    .OrderByDescending(x => x.Amount)];

                return new CategoryExpense(
                    category.Id,
                    category.Name,
                    category.Icon.Value,
                    category.Color.Value,
                    subcategoryExpenses.Sum(x => x.Amount),
                    subcategoryExpenses);
            })
            .OrderByDescending(x => x.Amount)];

        if (categories.Count <= MaxNumberOfCategories)
        {
            return categories;
        }

        List<CategoryExpense> topCategories = [.. categories.Take(MaxNumberOfCategories - 1)];
        decimal othersAmount = categories.Skip(MaxNumberOfCategories - 1).Sum(x => x.Amount);
        topCategories.Add(new CategoryExpense(null, OthersName, null, null, othersAmount, []));

        return topCategories;
    }
```

- [x] Verlo pasar: `dotnet build test/Aurora.Coinly.Application.UnitTests` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Dashboard.GetSummary.GetDashboardSummaryHandlerTests"` (sale con 0). Después, el proyecto entero: `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build` (sale con 0).
- [x] Commit: `Break down monthly expenses by category and subcategory` con los dos ficheros de Application, el fichero de test y este plan.

### Tarea 12: mapear subcategorías e iconos en EF Core

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Configurations/SubcategoryConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/CategoryConfiguration.cs`, `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs`, `src/Aurora.Coinly.Infrastructure/Database/ApplicationDbContext.cs`

Sin proyecto de tests: se verifica compilando Infrastructure (la migración, en la tarea 14, comprueba el modelo).

- [x] Ver el fallo de partida: `dotnet build src/Aurora.Coinly.Infrastructure`. Fallo esperado: `CategoryConfiguration` usa `Group`, `TransactionConfiguration` usa `Category`/`CategoryId` y `ApplicationDbContext` no implementa `ICoinlyDbContext.Subcategories`.
- [x] Reemplaza `CategoryConfiguration.cs`:

```csharp
using Aurora.Coinly.Domain.Categories;
using Aurora.Coinly.Domain.Shared;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(Category.MaxNameLength);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);

        builder.OwnsOne(x => x.Icon, y =>
        {
            y.Property(x => x.Value).HasColumnName("icon").HasMaxLength(Icon.MaxLength);
        });

        builder.OwnsOne(x => x.Color, y =>
        {
            y.Property(x => x.Value).HasColumnName("color").HasMaxLength(Color.MaxLength);
        });

        builder.Property(x => x.Notes).HasMaxLength(Category.MaxNotesLength);

        builder.HasIndex(x => x.UserId);
    }
}
```

- [x] Crea `SubcategoryConfiguration.cs`:

```csharp
using Aurora.Coinly.Domain.Categories;

namespace Aurora.Coinly.Infrastructure.Configurations;

internal sealed class SubcategoryConfiguration : IEntityTypeConfiguration<Subcategory>
{
    public void Configure(EntityTypeBuilder<Subcategory> builder)
    {
        builder.ToTable("subcategories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(Subcategory.MaxNameLength);

        builder.Ignore(x => x.Type);
        builder.Ignore(x => x.IsAvailable);

        builder
            .HasOne(x => x.Category)
            .WithMany(x => x.Subcategories)
            .HasForeignKey(x => x.CategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
```

  (`Restrict`: si EF llegara a tratar una subcategoría movida como huérfana, `SaveChanges` fallaría en lugar de borrarla.)
- [x] En `TransactionConfiguration.cs`, reemplaza la relación con `Category` por:

```csharp
        builder
            .HasOne(x => x.Subcategory)
            .WithMany()
            .HasForeignKey(x => x.SubcategoryId)
            .IsRequired();
```

- [x] En `ApplicationDbContext.cs`, añade `public DbSet<Subcategory> Subcategories { get; set; } = null!;` debajo de `public DbSet<Category> Categories { get; set; } = null!;`.
- [x] Verlo compilar: `dotnet build src/Aurora.Coinly.Infrastructure` (0 errores).
- [x] Commit: `Map subcategories and category icons in EF Core` con los cuatro ficheros y este plan.

### Tarea 13: endpoints de categorías y subcategorías

**Skill:** `create-feature`

**Ficheros:**
- Crear (en `src/Aurora.Coinly.Api/Endpoints/Categories/`): `ArchiveCategory.cs`, `ReactivateCategory.cs`, `CreateSubcategory.cs`, `UpdateSubcategory.cs`, `MoveSubcategory.cs`, `ArchiveSubcategory.cs`, `ReactivateSubcategory.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Categories/CreateCategory.cs`, `UpdateCategory.cs`, `GetCategories.cs`, `GetCategoryById.cs`; `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateExpenseTransaction.cs`, `CreateIncomeTransaction.cs`, `GetTransactions.cs`; `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`
- Borrar: `src/Aurora.Coinly.Api/Endpoints/Categories/DeleteCategory.cs`

- [x] Ver el fallo de partida: `dotnet build "Aurora Coinly.slnx"`. Fallo esperado: errores en `Aurora.Coinly.Api` (comandos y requests viejos, `DeleteCategoryCommand`).
- [x] Reemplaza `CreateCategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.Create;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class CreateCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "categories",
            async (
                [FromBody] CreateCategoryRequest request,
                ICommandHandler<CreateCategoryCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateCategoryCommand(
                    request.Name,
                    request.Type,
                    request.Icon,
                    request.Color,
                    request.Notes,
                    request.Subcategories ?? []);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateCategory")
            .WithTags(EndpointTags.Categories)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateCategoryRequest(
        string Name,
        [property: JsonConverter(typeof(JsonStringEnumConverter))]
        TransactionType Type,
        string Icon,
        string Color,
        string? Notes,
        IReadOnlyCollection<string>? Subcategories);
}
```

- [x] Reemplaza `UpdateCategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.Update;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class UpdateCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}",
            async (
                Guid id,
                [FromBody] UpdateCategoryRequest request,
                ICommandHandler<UpdateCategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateCategoryCommand(
                    id,
                    request.Name,
                    request.Icon,
                    request.Color,
                    request.Notes);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateCategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateCategoryRequest(
        string Name,
        string Icon,
        string Color,
        string? Notes);
}
```

- [x] Reemplaza `GetCategories.cs`:

```csharp
using Aurora.Coinly.Application.Categories;
using Aurora.Coinly.Application.Categories.GetList;
using Aurora.Coinly.Domain.Transactions;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class GetCategories : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
            "categories",
            async (
                [FromQuery(Name = "type")] TransactionType? type,
                IQueryHandler<GetCategoryListQuery, IReadOnlyCollection<CategoryModel>> handler,
                CancellationToken cancellationToken,
                [FromQuery(Name = "archived")] bool showArchived = false) =>
            {
                var query = new GetCategoryListQuery(type, showArchived);

                Result<IReadOnlyCollection<CategoryModel>> result = await handler.Handle(query, cancellationToken);

                return result.Match(Results.Ok, ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("GetCategories")
            .WithTags(EndpointTags.Categories)
            .Produces<IReadOnlyCollection<CategoryModel>>(StatusCodes.Status200OK)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] En `GetCategoryById.cs`, reemplaza `.Produces<ProblemDetails>(StatusCodes.Status204NoContent)` por `.Produces<ProblemDetails>(StatusCodes.Status404NotFound)`.
- [x] Borra `DeleteCategory.cs`.
- [x] Crea `ArchiveCategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.Archive;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ArchiveCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/archive",
            async (
                Guid id,
                ICommandHandler<ArchiveCategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchiveCategoryCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchiveCategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] Crea `ReactivateCategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.Reactivate;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ReactivateCategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/reactivate",
            async (
                Guid id,
                ICommandHandler<ReactivateCategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivateCategoryCommand(id);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivateCategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] Crea `CreateSubcategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.CreateSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class CreateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
            "categories/{id}/subcategories",
            async (
                Guid id,
                [FromBody] CreateSubcategoryRequest request,
                ICommandHandler<CreateSubcategoryCommand, Guid> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new CreateSubcategoryCommand(id, request.Name);

                Result<Guid> result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Created(string.Empty, result.Value),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("CreateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record CreateSubcategoryRequest(string Name);
}
```

- [x] Crea `UpdateSubcategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.UpdateSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class UpdateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}",
            async (
                Guid id,
                Guid subcategoryId,
                [FromBody] UpdateSubcategoryRequest request,
                ICommandHandler<UpdateSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new UpdateSubcategoryCommand(id, subcategoryId, request.Name);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("UpdateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record UpdateSubcategoryRequest(string Name);
}
```

- [x] Crea `MoveSubcategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.MoveSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class MoveSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/move",
            async (
                Guid id,
                Guid subcategoryId,
                [FromBody] MoveSubcategoryRequest request,
                ICommandHandler<MoveSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new MoveSubcategoryCommand(id, subcategoryId, request.TargetCategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("MoveSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }

    internal sealed record MoveSubcategoryRequest(Guid TargetCategoryId);
}
```

- [x] Crea `ArchiveSubcategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.ArchiveSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ArchiveSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/archive",
            async (
                Guid id,
                Guid subcategoryId,
                ICommandHandler<ArchiveSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ArchiveSubcategoryCommand(id, subcategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ArchiveSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] Crea `ReactivateSubcategory.cs`:

```csharp
using Aurora.Coinly.Application.Categories.ReactivateSubcategory;

namespace Aurora.Coinly.Api.Endpoints.Categories;

public sealed class ReactivateSubcategory : IBaseEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
            "categories/{id}/subcategories/{subcategoryId}/reactivate",
            async (
                Guid id,
                Guid subcategoryId,
                ICommandHandler<ReactivateSubcategoryCommand> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new ReactivateSubcategoryCommand(id, subcategoryId);

                Result result = await handler.Handle(command, cancellationToken);

                return result.Match(
                    () => Results.Accepted(string.Empty),
                    ApiResponses.Problem);
            })
            .RequireAuthorization()
            .WithName("ReactivateSubcategory")
            .WithTags(EndpointTags.Categories)
            .Produces(StatusCodes.Status202Accepted)
            .Produces<ProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
    }
}
```

- [x] Transacciones:
  - en `Endpoints/Transactions/CreateExpenseTransaction.cs` y `CreateIncomeTransaction.cs`, reemplaza `request.CategoryId,` por `request.SubcategoryId,` y, en el request, `Guid CategoryId,` por `Guid SubcategoryId,`; añade a ambos `.Produces<ProblemDetails>(StatusCodes.Status404NotFound)` detrás del 400;
  - en `Endpoints/Transactions/GetTransactions.cs`, añade debajo de la propiedad `CategoryId` de `GetTransactionsQueryParameters`:

```csharp
        [FromQuery(Name = "sid")]
        public Guid? SubcategoryId { get; set; }
```

    y en `new GetTransactionListQuery(...)` añade `queryParams.SubcategoryId,` detrás de `queryParams.CategoryId,`.
- [x] Reemplaza `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` (sustituye los marcadores `<...>` al usarlo):

```http
@host = http://localhost:5000/aurora/coinly
@token = <accessToken devuelto por auth/login>
@categoryId = <id de una categoría de gasto>
@subcategoryId = <id de una subcategoría de esa categoría>
@targetCategoryId = <id de otra categoría de gasto>

### Login
POST {{host}}/auth/login
Content-Type: application/json

{
  "email": "<email>",
  "password": "<password>"
}

### Create an expense category with subcategories
POST {{host}}/categories
Authorization: Bearer {{token}}
Content-Type: application/json

{
  "name": "Transporte",
  "type": "Expense",
  "icon": "car",
  "color": "#1E88E5",
  "notes": null,
  "subcategories": ["Combustible", "Peajes"]
}

### List active categories
GET {{host}}/categories
Authorization: Bearer {{token}}

### List expense categories, archived included
GET {{host}}/categories?type=Expense&archived=true
Authorization: Bearer {{token}}

### Get a category
GET {{host}}/categories/{{categoryId}}
Authorization: Bearer {{token}}

### Update a category
PUT {{host}}/categories/{{categoryId}}
Authorization: Bearer {{token}}
Content-Type: application/json

{
  "name": "Movilidad",
  "icon": "bus",
  "color": "#43A047",
  "notes": "Daily transport"
}

### Archive a category
PUT {{host}}/categories/{{categoryId}}/archive
Authorization: Bearer {{token}}

### Reactivate a category
PUT {{host}}/categories/{{categoryId}}/reactivate
Authorization: Bearer {{token}}

### Create a subcategory
POST {{host}}/categories/{{categoryId}}/subcategories
Authorization: Bearer {{token}}
Content-Type: application/json

{
  "name": "Parqueo"
}

### Rename a subcategory
PUT {{host}}/categories/{{categoryId}}/subcategories/{{subcategoryId}}
Authorization: Bearer {{token}}
Content-Type: application/json

{
  "name": "Peajes y parqueos"
}

### Move a subcategory to another category
PUT {{host}}/categories/{{categoryId}}/subcategories/{{subcategoryId}}/move
Authorization: Bearer {{token}}
Content-Type: application/json

{
  "targetCategoryId": "{{targetCategoryId}}"
}

### Archive a subcategory
PUT {{host}}/categories/{{categoryId}}/subcategories/{{subcategoryId}}/archive
Authorization: Bearer {{token}}

### Reactivate a subcategory
PUT {{host}}/categories/{{categoryId}}/subcategories/{{subcategoryId}}/reactivate
Authorization: Bearer {{token}}

### Transactions of a subcategory this month
GET {{host}}/transactions?from=2026-12-01&to=2026-12-31&sid={{subcategoryId}}
Authorization: Bearer {{token}}

### Dashboard
GET {{host}}/dashboard
Authorization: Bearer {{token}}
```

  (Comprueba la ruta del dashboard en `Endpoints/Dashboard/` y ajústala si no es `dashboard`.)
- [x] Verlo pasar: `dotnet build "Aurora Coinly.slnx"` (0 errores) y `dotnet test "Aurora Coinly.slnx" --no-build` (sale con 0; incluye `Aurora.Coinly.ArchitectureTests`, que comprueba nombres, `sealed` y visibilidad de los slices y endpoints nuevos y de `Icon`/`IconErrors`).
- [x] Commit: `Expose category and subcategory endpoints` con los siete endpoints nuevos, los cuatro de categorías modificados, `git rm src/Aurora.Coinly.Api/Endpoints/Categories/DeleteCategory.cs`, los tres de transacciones, `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` y este plan.

### Tarea 14: migración `RedesignCategories`

**Skill:** `domain-entity`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Infrastructure/Database/Migrations/<timestamp>_RedesignCategories.cs`, `<timestamp>_RedesignCategories.Designer.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`

- [x] Generar la migración: `dotnet ef migrations add RedesignCategories --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations`.
- [x] Antes de reemplazarlo, anota del `Up` generado los nombres de la PK, las FK y los índices (`pk_subcategories`, `fk_subcategories_categories_category_id`, `ix_subcategories_category_id`, `fk_transactions_subcategories_subcategory_id`, `ix_transactions_subcategory_id`, `ix_categories_user_id`). Si alguno difiere del código de abajo, usa el del scaffold: el snapshot manda.
- [x] Reemplaza el cuerpo de la clase `RedesignCategories` (deja el `using`, el namespace y los atributos tal como los generó EF) por:

```csharp
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // 1. Subcategories table
        migrationBuilder.CreateTable(
            name: "subcategories",
            schema: "coinly",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                category_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                is_archived = table.Column<bool>(type: "boolean", nullable: false),
                created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                archived_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_subcategories", x => x.id);
                table.ForeignKey(
                    name: "fk_subcategories_categories_category_id",
                    column: x => x.category_id,
                    principalSchema: "coinly",
                    principalTable: "categories",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_subcategories_category_id",
            schema: "coinly",
            table: "subcategories",
            column: "category_id");

        // 2. Category icon; existing rows get "tag"
        migrationBuilder.AddColumn<string>(
            name: "icon",
            schema: "coinly",
            table: "categories",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "tag");

        migrationBuilder.Sql("ALTER TABLE coinly.categories ALTER COLUMN icon DROP DEFAULT;");

        // 3. Archive replaces delete: deleted categories stay archived
        migrationBuilder.RenameColumn(
            name: "is_deleted",
            schema: "coinly",
            table: "categories",
            newName: "is_archived");

        migrationBuilder.RenameColumn(
            name: "deleted_on_utc",
            schema: "coinly",
            table: "categories",
            newName: "archived_on_utc");

        // 4. One "General" subcategory per existing category
        migrationBuilder.Sql("""
            INSERT INTO coinly.subcategories (id, category_id, name, is_archived, created_on_utc)
            SELECT gen_random_uuid(), c.id, 'General', false, c.created_on_utc
            FROM coinly.categories c;
            """);

        // 5. Transactions point to the "General" subcategory of their category
        migrationBuilder.AddColumn<Guid>(
            name: "subcategory_id",
            schema: "coinly",
            table: "transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE coinly.transactions t
            SET subcategory_id = s.id
            FROM coinly.subcategories s
            WHERE s.category_id = t.category_id;
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "subcategory_id",
            schema: "coinly",
            table: "transactions",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.DropForeignKey(
            name: "fk_transactions_categories_category_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.DropIndex(
            name: "ix_transactions_category_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.DropColumn(
            name: "category_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_subcategory_id",
            schema: "coinly",
            table: "transactions",
            column: "subcategory_id");

        migrationBuilder.AddForeignKey(
            name: "fk_transactions_subcategories_subcategory_id",
            schema: "coinly",
            table: "transactions",
            column: "subcategory_id",
            principalSchema: "coinly",
            principalTable: "subcategories",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        // 6. Removed columns and the user index
        migrationBuilder.DropColumn(
            name: "group",
            schema: "coinly",
            table: "categories");

        migrationBuilder.DropColumn(
            name: "max_days_to_reverse",
            schema: "coinly",
            table: "categories");

        migrationBuilder.CreateIndex(
            name: "ix_categories_user_id",
            schema: "coinly",
            table: "categories",
            column: "user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_categories_user_id",
            schema: "coinly",
            table: "categories");

        migrationBuilder.AddColumn<string>(
            name: "group",
            schema: "coinly",
            table: "categories",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "Other");

        migrationBuilder.AddColumn<int>(
            name: "max_days_to_reverse",
            schema: "coinly",
            table: "categories",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql("""
            ALTER TABLE coinly.categories ALTER COLUMN "group" DROP DEFAULT;
            ALTER TABLE coinly.categories ALTER COLUMN max_days_to_reverse DROP DEFAULT;
            """);

        // Transactions go back to the category of their subcategory
        migrationBuilder.AddColumn<Guid>(
            name: "category_id",
            schema: "coinly",
            table: "transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE coinly.transactions t
            SET category_id = s.category_id
            FROM coinly.subcategories s
            WHERE s.id = t.subcategory_id;
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "category_id",
            schema: "coinly",
            table: "transactions",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.DropForeignKey(
            name: "fk_transactions_subcategories_subcategory_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.DropIndex(
            name: "ix_transactions_subcategory_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.DropColumn(
            name: "subcategory_id",
            schema: "coinly",
            table: "transactions");

        migrationBuilder.CreateIndex(
            name: "ix_transactions_category_id",
            schema: "coinly",
            table: "transactions",
            column: "category_id");

        migrationBuilder.AddForeignKey(
            name: "fk_transactions_categories_category_id",
            schema: "coinly",
            table: "transactions",
            column: "category_id",
            principalSchema: "coinly",
            principalTable: "categories",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.RenameColumn(
            name: "is_archived",
            schema: "coinly",
            table: "categories",
            newName: "is_deleted");

        migrationBuilder.RenameColumn(
            name: "archived_on_utc",
            schema: "coinly",
            table: "categories",
            newName: "deleted_on_utc");

        migrationBuilder.DropColumn(
            name: "icon",
            schema: "coinly",
            table: "categories");

        migrationBuilder.DropTable(
            name: "subcategories",
            schema: "coinly");
    }
```

- [x] Verlo coherente: `dotnet build "Aurora Coinly.slnx"` (0 errores) y `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` (sin cambios pendientes).
- [x] Verificación manual sobre datos existentes:
  1. Restaura una copia de la base de staging en el PostgreSQL de `docker compose up -d` (o, si no hay copia, aplica `dotnet ef database update ReworkUsersAggregate ...` y crea a mano dos categorías con transacciones en el esquema viejo).
  2. `dotnet ef database update --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api`.
  3. Comprueba en `coinly`:

```sql
SELECT count(*) FROM coinly.transactions WHERE subcategory_id IS NULL;           -- 0
SELECT (SELECT count(*) FROM coinly.subcategories) = (SELECT count(*) FROM coinly.categories); -- true
SELECT c.name, s.name, count(t.id)
FROM coinly.categories c
JOIN coinly.subcategories s ON s.category_id = c.id
LEFT JOIN coinly.transactions t ON t.subcategory_id = s.id
GROUP BY c.name, s.name;                                                          -- una fila "General" por categoría con sus transacciones
```

  4. Baja con `dotnet ef database update ReworkUsersAggregate ...`, comprueba que `coinly.transactions.category_id` está relleno y no existe `coinly.subcategories`, y vuelve a subir.
> Desviación: la verificación manual se hizo en un PostgreSQL desechable (`docker run --rm postgres:latest`, puerto 55432, sin volumen) con datos sembrados a mano en el esquema viejo (dos categorías, una eliminada, y tres transacciones), no sobre una copia de staging. `Up`: 0 transacciones sin subcategoría, una "General" por categoría, la eliminada quedó archivada con su fecha, `icon` = `tag` sin default. `Down`: `subcategories` desaparece, todas las transacciones recuperan su `category_id` y vuelve la FK `fk_transactions_categories_category_id`. Volver a subir funciona. Antes de desplegar, conviene repetirla sobre una copia de staging.

- [x] Commit: `Add RedesignCategories migration` con los dos ficheros de la migración, `ApplicationDbContextModelSnapshot.cs` y este plan.

### Tarea 15: documentar el rediseño en las rules

**Skill:** —

**Ficheros:**
- Modificar: `.claude/rules/domain-model.md`, `.claude/rules/startup-and-migrations.md`, `CLAUDE.md`

- [x] En `.claude/rules/domain-model.md`:
  - en "Enums live in their owning aggregate folder", quita `` `CategoryGroup` `` de la lista de ejemplos;
  - reemplaza el párrafo de "Soft delete" por:

```markdown
Wallets and payment methods are soft-deleted (`IsDeleted`, `DeletedOnUtc`, a `Delete(DateTime)` method that fails with `{Entity}Errors.IsDeleted` when repeated). Lists hide deleted rows unless the query asks for them (`ShowDeleted`). Other mutators refuse to act on a deleted entity with the same error. Transactions are not deleted but move to `TransactionStatus.Removed`.

Categories are archived instead (`IsArchived`, `ArchivedOnUtc`, `Archive`/`Reactivate`), and so are their subcategories (`ArchiveSubcategory`/`ReactivateSubcategory`). A subcategory is unavailable when it or its category is archived (`Subcategory.IsAvailable`): archiving a category writes nothing to its subcategories, so reactivating it brings back exactly the ones not archived on their own. Transactions keep pointing to archived subcategories; only new transactions are refused.
```

- [x] En `.claude/rules/startup-and-migrations.md`, reemplaza la línea "Migrations so far: ..." por:

```markdown
- Migrations so far: `InitialMigration`, `IncreaseColorMaxLength`, `IncreaseEmailMaxLength`, `ReworkUsersAggregate` and `RedesignCategories`. `ReworkUsersAggregate` deletes every row of `user_tokens` (their raw tokens can't become hashes), so everyone logs in again after it runs. `RedesignCategories` is hand-edited with SQL: it creates a "General" subcategory per existing category and points every transaction to it, so staging keeps its data. Don't edit an applied migration; add a new one.
```

- [x] En `CLAUDE.md`, sección "Domain model", reemplaza "Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `DateRange` in `Domain/Shared`, and `Email` and `Password` in `Domain/Users`." por "Value objects are `sealed record`s that implement the marker `IValueObject`: `Money`, `Currency`, `Color`, `DateRange` in `Domain/Shared`, `Icon` in `Domain/Categories`, and `Email` and `Password` in `Domain/Users`."
- [x] Commit: `Document the category redesign in rules` con los tres ficheros y este plan.

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0.
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` no informa cambios.
- [x] Agente `code-reviewer` con la lista de ficheros de este plan, el spec y lo que queda fuera de alcance (catálogo COI-3, clasificación de presupuesto, error de "deshacer pago", multimoneda).
- [x] Verificación manual con `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`, la API en marcha (`dotnet run --project src/Aurora.Coinly.Api`) y el token de `auth/login`:
  - **COI-1.1:** crear "Transporte" (gasto, icono `car`) con "Combustible" y "Peajes" → 201; `GET categories` la muestra con sus dos subcategorías y sin grupo ni días.
  - **COI-1.2:** registrar un gasto en "Peajes"; renombrar la categoría y la subcategoría y cambiar el icono → `GET transactions` muestra los datos nuevos en la transacción.
  - **COI-1.3:** mover "Peajes" a otra categoría de gasto → 202 y su transacción aparece filtrando por la categoría nueva (`cid`); moverla a una de ingreso → 400 `Category.TypeMismatch`. En la base, `coinly.subcategories.category_id` de "Peajes" cambió y la fila sigue existiendo.
  - **COI-1.4:** `POST transactions/expense` con el id de una categoría → 400 `Category.SubcategoryRequired`; con una subcategoría de ingreso → 400 `Category.InvalidType`.
  - **COI-1.5:** con el token de otro usuario, `GET`, `PUT`, `POST .../subcategories` y `move` sobre las categorías del primero → 404.
  - **COI-2.1:** archivar "Transporte" → desaparece de `GET categories` y aparece con sus subcategorías archivadas en `GET categories?archived=true`; archivar solo "Peajes" deja activas "Transporte" y "Combustible".
  - **COI-2.2:** registrar un gasto en una subcategoría archivada → 400 `Category.SubcategoryIsArchived`; crear o mover una subcategoría dentro de una categoría archivada → 400 `Category.IsArchived`.
  - **COI-2.3:** tras archivar, la transacción existente sigue mostrando "Transporte › Peajes" y sigue contando en el dashboard.
  - **COI-2.4:** reactivar "Transporte" → vuelven sus subcategorías salvo la archivada antes por separado; reactivar esa subcategoría con la categoría archivada → 400 `Category.IsArchived`.
  - **COI-2.5:** con el token de otro usuario, archivar o reactivar → 404.
  - **Unicidad:** crear o renombrar una categoría de gasto con el nombre de otra de gasto (cambiando mayúsculas) → 409 `Category.NameAlreadyExists`; el mismo nombre en una de ingreso → 201/202.
  - **COI-4:** `GET dashboard` → `expensesByCategory` trae icono, color y subcategorías, sin `expensesByGroup`; un gasto eliminado y un ingreso del mes no suman.
