# Catálogo sugerido de categorías — Plan de implementación

**Fecha:** 2026-12-22
**Estado:** Aprobado
**Tickets:** COI-3
**Rama:** `feature/category-redesign` · **PR:** —
**Spec:** `docs/features/2026-001-category-redesign/starter-catalog.design.md`

**Objetivo:** que una persona sin categorías pueda cargar con una sola petición el catálogo sugerido de 17 categorías (14 de gasto con 72 subcategorías y 3 de ingreso con 10) y usarlo como si lo hubiera creado ella.

**Arquitectura:** el catálogo vive en código, en la clase `internal static StarterCategoryCatalog` de `Application/Categories/LoadCatalog/` (enfoque A del spec). `LoadCategoryCatalogHandler` comprueba que la persona no tenga ninguna categoría, ni activa ni archivada, construye cada una con `Icon.Create`, `Color.Create` y `Category.Create`, y las guarda con un único `SaveChangesAsync`. `POST categories/catalog` expone el comando. No hay migración, ni eventos de dominio, ni cambios en el modelo de EF.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (`unit-tests.md`, `ef-core-queries.md`, `architecture-tests.md`).
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. El orden de los pasos y la verificación los marca este plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- La rama ya existe: `feature/category-redesign`, con COI-1, COI-2 y COI-4 ya implementadas. COI-3 se implementa en ella; no se crea otra rama.
- Añade los ficheros uno a uno (`git add <fichero>`), nunca `git add -A` ni `git add .`.
- **Nunca** entran en un commit: `docs/Egresos_clasificados.xlsx` (sin versionar a propósito), `docs/reviews/short-term-remediation.md` (cambios locales del usuario), `src/Aurora.Coinly.Api/appsettings.Development.json` y `.claude/settings.local.json`.
- Los mensajes de commit terminan con:

  ```
  Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
  Claude-Session: https://claude.ai/code/session_01NynDL52wRrryUiLPoqHafM
  ```

- La compilación trata los avisos como errores, también en los proyectos de tests. `MSB3021` / `MSB3027` (fichero bloqueado) significa que la API está corriendo: pide al usuario que la detenga.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad |
|---|---|---|
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` | Crear | El contenido del catálogo: las 17 entradas con nombre, tipo, icono, color y subcategorías, en el orden del spec |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` | Crear | Que cada entrada se construye con el dominio, los recuentos por tipo, nombres únicos por tipo y colores distintos |
| `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs` | Modificar | Error `CatalogRequiresNoCategories` (`Conflict`) |
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogCommand.cs` | Crear | Comando sin parámetros |
| `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs` | Crear | Comprueba que no haya categorías, construye el catálogo y lo guarda |
| `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` | Crear | Carga completa, 409 con categorías activas o archivadas, filtro por usuario y copias independientes |
| `src/Aurora.Coinly.Api/Endpoints/Categories/LoadCategoryCatalog.cs` | Crear | `POST categories/catalog` → 201 sin cuerpo |
| `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` | Modificar | Petición de ejemplo para cargar el catálogo |

## Tareas

### Tarea 1: Contenido del catálogo sugerido

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs`

- [x] Escribir el test que falla, en `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs`:

  ```csharp
  using Aurora.Coinly.Application.Categories.LoadCatalog;

  namespace Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog;

  public sealed class StarterCategoryCatalogTests
  {
      [Fact]
      public void Should_BuildEveryEntry_When_CreatedThroughTheDomain()
      {
          foreach (StarterCategoryCatalog.CatalogCategory entry in StarterCategoryCatalog.Categories)
          {
              // Arrange
              Result<Icon> icon = Icon.Create(entry.Icon);
              Result<Color> color = Color.Create(entry.Color);

              // Act
              Result<Category> category = Category.Create(
                  CategoryCommandData.UserId,
                  entry.Name,
                  entry.Type,
                  icon.Value,
                  color.Value,
                  null,
                  entry.Subcategories,
                  CategoryCommandData.UtcNow);

              // Assert
              icon.IsSuccessful.Should().BeTrue(entry.Icon);
              color.IsSuccessful.Should().BeTrue(entry.Color);
              category.IsSuccessful.Should().BeTrue(entry.Name);
              category.Value.Subcategories.Should().HaveCount(entry.Subcategories.Count);
          }
      }

      [Theory]
      [InlineData(TransactionType.Expense, 14, 72)]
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
      public void Should_GiveEachCategoryADistinctColor_When_ComparingAllEntries()
      {
          // Act
          var colors = StarterCategoryCatalog.Categories.Select(x => x.Color.ToUpperInvariant()).ToList();

          // Assert
          colors.Should().HaveCount(17);
          colors.Should().OnlyHaveUniqueItems();
      }
  }
  ```

- [x] Para que compile, crear el stub en `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs`:

  ```csharp
  namespace Aurora.Coinly.Application.Categories.LoadCatalog;

  internal static class StarterCategoryCatalog
  {
      internal static IReadOnlyCollection<CatalogCategory> Categories { get; } = [];

      internal sealed record CatalogCategory(
          string Name,
          TransactionType Type,
          string Icon,
          string Color,
          IReadOnlyCollection<string> Subcategories);
  }
  ```

- [x] Verlo fallar: `dotnet build "Aurora Coinly.slnx"` y después `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog.StarterCategoryCatalogTests"`. Fallo esperado: los dos casos de `Should_HaveExpectedCounts_When_GroupedByType` (0 entradas en lugar de 14 y 3) y `Should_GiveEachCategoryADistinctColor_When_ComparingAllEntries` (0 colores en lugar de 17). Los otros dos pasan sin entradas.

- [x] Implementar el catálogo completo en `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs` (guardar en UTF-8; los nombres llevan tildes):

  ```csharp
  namespace Aurora.Coinly.Application.Categories.LoadCatalog;

  // Starter catalog offered to a person with no categories. Content, not a business rule:
  // changing it never touches categories that were already loaded.
  internal static class StarterCategoryCatalog
  {
      internal static IReadOnlyCollection<CatalogCategory> Categories { get; } =
      [
          new(
              "Vivienda",
              TransactionType.Expense,
              "house",
              "#6366F1",
              ["Arriendo", "Hipoteca", "Alícuota", "Mantenimiento y reparaciones", "Jardín y limpieza", "Seguro de vivienda", "Impuestos y tasas"]),
          new(
              "Servicios básicos",
              TransactionType.Expense,
              "plug",
              "#F59E0B",
              ["Luz", "Agua", "Gas", "Internet", "Telefonía"]),
          new(
              "Víveres",
              TransactionType.Expense,
              "shopping-cart",
              "#22C55E",
              ["Supermercado", "Tiendas", "Panadería y pastelería", "Otros alimentos"]),
          new(
              "Restaurantes y delivery",
              TransactionType.Expense,
              "utensils",
              "#F97316",
              ["Restaurantes y cafés", "Comida rápida", "Delivery"]),
          new(
              "Transporte y vehículos",
              TransactionType.Expense,
              "car",
              "#3B82F6",
              ["Combustible", "Mantenimiento y reparaciones", "Parqueo y peajes", "Tasas", "Seguro de vehículo", "Taxis y apps", "Transporte público", "Multas"]),
          new(
              "Salud",
              TransactionType.Expense,
              "heart-pulse",
              "#EF4444",
              ["Seguro médico", "Consultas y exámenes", "Medicinas", "Suplementos", "Gimnasio"]),
          new(
              "Educación",
              TransactionType.Expense,
              "graduation-cap",
              "#0EA5E9",
              ["Colegiaturas y matrículas", "Cursos y libros", "Útiles escolares"]),
          new(
              "Compras y hogar",
              TransactionType.Expense,
              "shopping-bag",
              "#EC4899",
              ["Ropa y calzado", "Accesorios", "Joyería", "Cuidado personal", "Artículos para el hogar", "Herramientas", "Mascotas", "Papelería"]),
          new(
              "Ocio y viajes",
              TransactionType.Expense,
              "plane",
              "#14B8A6",
              ["Viajes", "Cine y teatro", "Deportes", "Paseos"]),
          new(
              "Suscripciones y tecnología",
              TransactionType.Expense,
              "smartphone",
              "#8B5CF6",
              ["Streaming", "Software", "Electrónicos"]),
          new(
              "Finanzas e impuestos",
              TransactionType.Expense,
              "landmark",
              "#64748B",
              ["Comisiones bancarias", "Intereses", "Préstamos", "Impuestos", "Seguridad social", "Seguro de vida", "Seguros de tarjetas", "Trámites"]),
          new(
              "Trabajo y negocio",
              TransactionType.Expense,
              "briefcase",
              "#A16207",
              ["Herramientas y software", "Equipos de trabajo", "Servicios profesionales", "Comisiones"]),
          new(
              "Ahorro e inversión",
              TransactionType.Expense,
              "piggy-bank",
              "#10B981",
              ["Ahorro", "Fondo de emergencia", "Inversiones", "Bienes raíces"]),
          new(
              "Otros",
              TransactionType.Expense,
              "ellipsis",
              "#78716C",
              ["Regalos", "Celebraciones", "Donaciones", "Colaboraciones", "Loterías y apuestas", "Gastos menores"]),
          new(
              "Trabajo",
              TransactionType.Income,
              "wallet",
              "#16A34A",
              ["Sueldo", "Bonos y comisiones", "Trabajo independiente"]),
          new(
              "Inversiones",
              TransactionType.Income,
              "trending-up",
              "#0D9488",
              ["Intereses", "Dividendos y rendimientos", "Arriendos cobrados"]),
          new(
              "Otros ingresos",
              TransactionType.Income,
              "circle-plus",
              "#84CC16",
              ["Regalos recibidos", "Reembolsos", "Ventas", "Varios"]),
      ];

      internal sealed record CatalogCategory(
          string Name,
          TransactionType Type,
          string Icon,
          string Color,
          IReadOnlyCollection<string> Subcategories);
  }
  ```

- [x] Verlo pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog.StarterCategoryCatalogTests"` → 5 tests pasan, exit 0.
- [x] `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build` → exit 0.
- [x] Commit: `Add the starter category catalog` con `src/Aurora.Coinly.Application/Categories/LoadCatalog/StarterCategoryCatalog.cs`, `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/StarterCategoryCatalogTests.cs` y este plan.

### Tarea 2: Comando y handler que cargan el catálogo

**Skill:** `create-feature`

El error de dominio entra en esta tarea, como pide el paso 2 de `create-feature` ("check the domain first"): no tiene comportamiento propio y solo lo usa este handler, cuyos tests lo cubren.

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`
- Crear: `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogCommand.cs`
- Crear: `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs`
- Test: `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs`

- [x] Escribir el test que falla, en `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs`:

  ```csharp
  using Aurora.Coinly.Application.Categories.LoadCatalog;

  namespace Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog;

  public sealed class LoadCategoryCatalogHandlerTests
  {
      private readonly ICoinlyDbContext _dbContext = Substitute.For<ICoinlyDbContext>();
      private readonly IUserContext _userContext = Substitute.For<IUserContext>();
      private readonly IDateTimeService _dateTimeService = Substitute.For<IDateTimeService>();
      private readonly LoadCategoryCatalogHandler _handler;

      public LoadCategoryCatalogHandlerTests()
      {
          _userContext.UserId.Returns(CategoryCommandData.UserId);
          _dateTimeService.UtcNow.Returns(CategoryCommandData.UtcNow);
          _handler = new LoadCategoryCatalogHandler(_dbContext, _userContext, _dateTimeService);
      }

      [Fact]
      public async Task Should_AddEveryCatalogCategory_When_UserHasNoCategories()
      {
          // Arrange
          List<Category> added = SeedAndCaptureAdded();

          // Act
          Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          // Assert
          result.IsSuccessful.Should().BeTrue();
          added.Should().HaveCount(17);
          added.Should().OnlyContain(x =>
              x.UserId == CategoryCommandData.UserId &&
              !x.IsArchived &&
              x.Notes == null &&
              x.CreatedOnUtc == CategoryCommandData.UtcNow);
          added.Select(x => (x.Name, x.Type, Icon: x.Icon.Value, Color: x.Color.Value))
              .Should()
              .Equal(StarterCategoryCatalog.Categories.Select(x => (x.Name, x.Type, x.Icon, x.Color)));

          foreach ((Category category, StarterCategoryCatalog.CatalogCategory entry) in added.Zip(StarterCategoryCatalog.Categories))
          {
              category.Subcategories.Select(x => x.Name).Should().Equal(entry.Subcategories);
              category.Subcategories.Should().OnlyContain(x => !x.IsArchived);
          }

          await _dbContext.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
      }

      [Fact]
      public async Task Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasActiveCategory()
      {
          // Arrange
          Category existing = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
          List<Category> added = SeedAndCaptureAdded(existing);

          // Act
          Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          // Assert
          result.IsSuccessful.Should().BeFalse();
          result.Error.Should().Be(CategoryErrors.CatalogRequiresNoCategories);
          added.Should().BeEmpty();
          await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
      }

      [Fact]
      public async Task Should_ReturnCatalogRequiresNoCategoriesError_When_UserHasOnlyArchivedCategories()
      {
          // Arrange
          Category archived = CategoryCommandData.GetCategory(CategoryCommandData.UserId, "Transporte");
          archived.Archive(CategoryCommandData.UtcNow);
          List<Category> added = SeedAndCaptureAdded(archived);

          // Act
          Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          // Assert
          result.IsSuccessful.Should().BeFalse();
          result.Error.Should().Be(CategoryErrors.CatalogRequiresNoCategories);
          added.Should().BeEmpty();
          await _dbContext.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
      }

      [Fact]
      public async Task Should_LoadCatalog_When_OnlyOtherUsersHaveCategories()
      {
          // Arrange
          Category otherUserCategory = CategoryCommandData.GetCategory(CategoryCommandData.OtherUserId, "Transporte");
          List<Category> added = SeedAndCaptureAdded(otherUserCategory);

          // Act
          Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          // Assert
          result.IsSuccessful.Should().BeTrue();
          added.Should().HaveCount(17);
          added.Should().OnlyContain(x => x.UserId == CategoryCommandData.UserId);
      }

      [Fact]
      public async Task Should_LoadOriginalCatalog_When_AnotherUserChangedTheirs()
      {
          // Arrange: the first user loads the catalog, renames "Otros" and archives it
          List<Category> addedForFirstUser = SeedAndCaptureAdded();
          await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          Category changed = addedForFirstUser.Single(x => x.Name == "Otros");
          changed.Update("Varios", changed.Icon, changed.Color, null, CategoryCommandData.UtcNow);
          changed.Archive(CategoryCommandData.UtcNow);

          _userContext.UserId.Returns(CategoryCommandData.OtherUserId);
          List<Category> addedForSecondUser = SeedAndCaptureAdded([.. addedForFirstUser]);

          // Act
          Result result = await _handler.Handle(new LoadCategoryCatalogCommand(), CancellationToken.None);

          // Assert
          result.IsSuccessful.Should().BeTrue();
          addedForSecondUser.Select(x => x.Name)
              .Should()
              .Equal(StarterCategoryCatalog.Categories.Select(x => x.Name));
          addedForSecondUser.Should().OnlyContain(x => x.UserId == CategoryCommandData.OtherUserId && !x.IsArchived);
          addedForSecondUser.Select(x => x.Id).Should().NotIntersectWith(addedForFirstUser.Select(x => x.Id));
      }

      // Backs Categories with the given rows and collects what the handler passes to AddRange
      private List<Category> SeedAndCaptureAdded(params Category[] existing)
      {
          List<Category> added = [];
          DbSet<Category> categories = _dbContext.Seed(c => c.Categories, existing);
          categories
              .When(x => x.AddRange(Arg.Any<IEnumerable<Category>>()))
              .Do(call => added.AddRange(call.Arg<IEnumerable<Category>>()));

          return added;
      }
  }
  ```

- [x] Para que compile, añadir el error de dominio (código definitivo) al final de `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`, justo después de `SameCategory`:

  ```csharp
      public static readonly BaseError CatalogRequiresNoCategories = BaseError.Conflict(
          "Category.CatalogRequiresNoCategories",
          "The starter catalog can only be loaded when you have no categories.");
  ```

  y crear el comando (código definitivo) en `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogCommand.cs`:

  ```csharp
  namespace Aurora.Coinly.Application.Categories.LoadCatalog;

  public sealed record LoadCategoryCatalogCommand : ICommand;
  ```

  y el stub del handler en `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs`. Lee sus parámetros con un descarte para que el aviso CS9113 (parámetro sin leer) no rompa la compilación:

  ```csharp
  namespace Aurora.Coinly.Application.Categories.LoadCatalog;

  internal sealed class LoadCategoryCatalogHandler(
      ICoinlyDbContext dbContext,
      IUserContext userContext,
      IDateTimeService dateTimeService) : ICommandHandler<LoadCategoryCatalogCommand>
  {
      public Task<Result> Handle(
          LoadCategoryCatalogCommand command,
          CancellationToken cancellationToken)
      {
          _ = (dbContext, userContext, dateTimeService);

          return Task.FromResult(Result.Ok());
      }
  }
  ```

- [x] Verlo fallar: `dotnet build "Aurora Coinly.slnx"` y después `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog.LoadCategoryCatalogHandlerTests"`. Fallo esperado: los 5 tests. Los de carga reciben 0 categorías en lugar de 17, y los de error reciben un resultado correcto en lugar de `CatalogRequiresNoCategories`.

- [x] Implementar el handler en `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs`:

  ```csharp
  namespace Aurora.Coinly.Application.Categories.LoadCatalog;

  internal sealed class LoadCategoryCatalogHandler(
      ICoinlyDbContext dbContext,
      IUserContext userContext,
      IDateTimeService dateTimeService) : ICommandHandler<LoadCategoryCatalogCommand>
  {
      public async Task<Result> Handle(
          LoadCategoryCatalogCommand command,
          CancellationToken cancellationToken)
      {
          // The catalog only loads into an empty list: archived categories count too
          bool hasCategories = await dbContext
              .Categories
              .AnyAsync(x => x.UserId == userContext.UserId, cancellationToken);

          if (hasCategories)
          {
              return Result.Fail(CategoryErrors.CatalogRequiresNoCategories);
          }

          DateTime utcNow = dateTimeService.UtcNow;
          List<Category> categories = [];

          foreach (StarterCategoryCatalog.CatalogCategory entry in StarterCategoryCatalog.Categories)
          {
              Result<Icon> icon = Icon.Create(entry.Icon);
              if (!icon.IsSuccessful)
              {
                  return Result.Fail(icon.Error);
              }

              Result<Color> color = Color.Create(entry.Color);
              if (!color.IsSuccessful)
              {
                  return Result.Fail(color.Error);
              }

              Result<Category> category = Category.Create(
                  userContext.UserId,
                  entry.Name,
                  entry.Type,
                  icon.Value,
                  color.Value,
                  null,
                  entry.Subcategories,
                  utcNow);

              if (!category.IsSuccessful)
              {
                  return Result.Fail(category.Error);
              }

              categories.Add(category.Value);
          }

          dbContext.Categories.AddRange(categories);

          await dbContext.SaveChangesAsync(cancellationToken);

          return Result.Ok();
      }
  }
  ```

- [x] Verlo pasar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Categories.LoadCatalog.LoadCategoryCatalogHandlerTests"` → 5 tests pasan, exit 0.
- [x] `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build` → exit 0. Comprueba que el comando es `sealed` con sufijo `Command`, que el handler es `sealed` y no público y se llama como el caso de uso, y que el error tiene el prefijo `Category.`.
- [x] Commit: `Load the starter category catalog for a user with no categories` con `src/Aurora.Coinly.Domain/Categories/CategoryErrors.cs`, `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogCommand.cs`, `src/Aurora.Coinly.Application/Categories/LoadCatalog/LoadCategoryCatalogHandler.cs`, `test/Aurora.Coinly.Application.UnitTests/Categories/LoadCatalog/LoadCategoryCatalogHandlerTests.cs` y este plan.

### Tarea 3: Endpoint `POST categories/catalog`

**Skill:** `create-feature`

Los endpoints no tienen tests unitarios: se verifican con la compilación, las pruebas de arquitectura y a mano.

**Ficheros:**
- Crear: `src/Aurora.Coinly.Api/Endpoints/Categories/LoadCategoryCatalog.cs`
- Modificar: `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`

- [x] Crear el endpoint en `src/Aurora.Coinly.Api/Endpoints/Categories/LoadCategoryCatalog.cs`:

  ```csharp
  using Aurora.Coinly.Application.Categories.LoadCatalog;

  namespace Aurora.Coinly.Api.Endpoints.Categories;

  public sealed class LoadCategoryCatalog : IBaseEndpoint
  {
      public void MapEndpoint(IEndpointRouteBuilder app)
      {
          app.MapPost(
              "categories/catalog",
              async (
                  ICommandHandler<LoadCategoryCatalogCommand> handler,
                  CancellationToken cancellationToken) =>
              {
                  Result result = await handler.Handle(new LoadCategoryCatalogCommand(), cancellationToken);

                  return result.Match(
                      () => Results.Created(string.Empty, null),
                      ApiResponses.Problem);
              })
              .RequireAuthorization()
              .WithName("LoadCategoryCatalog")
              .WithTags(EndpointTags.Categories)
              .Produces(StatusCodes.Status201Created)
              .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
              .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
      }
  }
  ```

- [x] En `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`, añadir esta petición justo antes de `### List active categories`, dejando una línea en blanco antes y otra después:

  ```http
  ### Load the starter category catalog (only for a user with no categories)
  POST {{host}}/categories/catalog
  Authorization: Bearer {{token}}
  ```

- [x] `dotnet build "Aurora Coinly.slnx"` → sin errores ni avisos.
- [x] `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build` → exit 0 (el endpoint es `public sealed`).
- [ ] Verificación manual rápida, con la API en marcha (`dotnet run --project src/Aurora.Coinly.Api`), un usuario sin categorías y el token de `POST {{host}}/auth/login`:
  - `POST {{host}}/categories/catalog` → `201 Created` sin cuerpo.
  - Repetir la misma petición → `409 Conflict`, con un `ProblemDetails` cuyo título nombra `Category.CatalogRequiresNoCategories`.
  - En Swagger (`/swagger`), `POST /aurora/coinly/categories/catalog` aparece bajo la etiqueta de categorías.
  > Pendiente: no se pudo hacer durante la ejecución porque no había PostgreSQL local (la API aplica las migraciones al arrancar). Queda para el usuario junto con la verificación final.
- [x] Commit: `Expose the starter category catalog endpoint` con `src/Aurora.Coinly.Api/Endpoints/Categories/LoadCategoryCatalog.cs`, `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http` y este plan.

## Verificación final

- [ ] `dotnet test "Aurora Coinly.slnx"` sale con 0. Respecto a antes del plan, hay 10 tests más en `Aurora.Coinly.Application.UnitTests`: 5 en `StarterCategoryCatalogTests` y 5 en `LoadCategoryCatalogHandlerTests`.
- [ ] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api`, con el build al día → sin cambios pendientes (el plan no toca el modelo de EF).
- [ ] Agente `code-reviewer` sobre los ficheros del mapa, con el spec y lo que queda fuera de alcance: otros idiomas, ofrecer el catálogo al registrarse, vista previa, carga parcial, recarga y el índice único en `(user_id, type, name)`.
- [ ] Verificación manual, con `src/Aurora.Coinly.Api/Aurora.Coinly.Api.http`, un usuario sin categorías y el token de `auth/login`:
  1. `POST {{host}}/categories/catalog` → 201. `GET {{host}}/categories?type=Expense` → 14 categorías y `GET {{host}}/categories?type=Income` → 3, cada una con su icono, su color y sus subcategorías.
  2. En la base de datos, con el id del usuario:

     ```sql
     SELECT count(*) FROM coinly.categories WHERE user_id = '<id del usuario>';
     -- 17
     SELECT count(*)
     FROM coinly.subcategories s
     JOIN coinly.categories c ON c.id = s.category_id
     WHERE c.user_id = '<id del usuario>';
     -- 82
     ```

  3. Registrar un gasto en la subcategoría "Combustible" (`POST {{host}}/transactions/expense` con su `subcategoryId`) → 201 (criterio 1).
  4. Repetir `POST {{host}}/categories/catalog` → 409 `Category.CatalogRequiresNoCategories`; `GET {{host}}/categories` no cambia (criterio 2).
  5. Renombrar "Otros" (`PUT {{host}}/categories/{id}`), mover "Delivery" a "Víveres" (`PUT {{host}}/categories/{id}/subcategories/{subcategoryId}/move`) y archivar "Educación" (`PUT {{host}}/categories/{id}/archive`) → 202 en los tres (criterio 3).
  6. Con un segundo usuario, `POST {{host}}/categories/catalog` → 201, y `GET {{host}}/categories` devuelve el catálogo original, sin los cambios del paso 5 (criterio 4).
  7. Con el primer usuario, archivar todas sus categorías y repetir `POST {{host}}/categories/catalog` → 409 (criterio 2, solo con archivadas).
