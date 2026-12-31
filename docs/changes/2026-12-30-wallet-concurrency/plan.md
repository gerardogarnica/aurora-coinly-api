# Operaciones simultáneas en wallets y transacciones — Plan de implementación

**Fecha:** 2026-12-30
**Estado:** Implementado
**Tickets:** —
**Rama:** `feature/wallet-concurrency` · **PR:** #20
**Spec:** `docs/changes/2026-12-30-wallet-concurrency/design.md`

**Objetivo:** si dos operaciones simultáneas cambian el mismo wallet o la misma transacción, solo una se guarda y la otra recibe un 409.

**Arquitectura:** `Wallet` y `Transaction` usan el token `xmin` que ya usan `User` y `UserToken`. Un decorador nuevo, `ConcurrencyBehavior`, envuelve cada handler de comando y convierte el conflicto en `Concurrency.ConcurrentUpdate`. Los handlers que mueven dinero no se tocan.

## Restricciones globales

- Reglas de `CLAUDE.md` y de `.claude/rules/` (en especial `concurrency.md`, `unit-tests.md` y `architecture-tests.md`): warnings como errores, comportamientos `internal sealed`, `Result` en lugar de excepciones.
- Cada tarea se implementa siguiendo la skill indicada en su línea **Skill:**. Invócala (Skill tool) antes de escribir el código de la tarea, aunque empieces sin contexto. Los tests de Application siguen `.claude/rules/unit-tests.md`, porque la skill `unit-testing` solo cubre Domain.
- Las rules y las skills dicen, hasta la tarea 5, que cada handler captura el conflicto. Si contradicen este plan, manda el plan.
- Se ejecuta con la skill `execute-plan`. Aprobar el plan (`**Estado:** Aprobado`) autoriza un commit por tarea; nunca push ni PR sin que el usuario lo pida.
- **Antes de la tarea 1** hay documentos sin commitear: `docs/changes/2026-12-30-wallet-concurrency/` y `docs/README.md`. Pregunta al usuario si van en un commit de documentación propio.
- La rama sale de `origin/staging`.
- Los commits añaden los ficheros uno por uno (`git add <fichero>`), nunca `git add -A` ni `git add .`. Los mensajes terminan con las líneas de atribución que indique la sesión.
- **No entran en ningún commit** `docs/Egresos_clasificados.xlsx` (nunca se versiona, y el repo es público: ningún dato suyo va en código ni documentos), `src/Aurora.Coinly.Api/appsettings.Development.json` ni `.claude/settings.local.json`.
- **Cómo leer el código:** los ficheros nuevos están completos. Los cambios van en bloques `diff`: se quitan las líneas con `-` y se añaden las líneas con `+`; `@@` separa partes del mismo fichero.
- **El código ya se probó** el 2026-12-30 en una copia del repo, desde `staging` en `f8e8665`: los tests de cada tarea, la migración y las peticiones simultáneas de la verificación final. Los números de tests son los de esa copia: si `staging` ha avanzado, pueden ser mayores.
- Cada tarea dice cómo fallan sus tests antes de implementar. Si el fallo es otro, para.
- Si `dotnet build` falla con `MSB3021`/`MSB3027`, la API está corriendo: pide que la detengan. No pares los contenedores `Aurora.Coinly.*` del usuario; las pruebas de este plan usan una base y un puerto propios.

## Mapa de ficheros

| Fichero | Acción | Responsabilidad | Tarea |
|---|---|---|---|
| `src/Aurora.Coinly.Application/Abstractions/Data/ConcurrencyErrors.cs` | Crear | Error común del conflicto | 1 |
| `src/Aurora.Coinly.Application/Abstractions/Behaviors/ConcurrencyBehavior.cs` | Crear | Convierte el conflicto en ese error | 1 |
| `src/Aurora.Coinly.Application/DependencyInjection.cs` | Modificar | Registra el decorador, el más interno | 1 |
| `test/Aurora.Coinly.Application.UnitTests/Abstractions/Behaviors/ConcurrencyBehaviorTests.cs` | Crear | Tests del comportamiento | 1 |
| `src/Aurora.Coinly.Application/Users/UpdateUser/UpdateUserHandler.cs` | Modificar | Sin su `catch` | 2 |
| `src/Aurora.Coinly.Domain/Users/UserErrors.cs` | Modificar | Sin `ConcurrentUpdate` | 2 |
| `src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs` | Modificar | Token `xmin` | 3 |
| `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs` | Modificar | Token `xmin` | 3 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_AddConcurrencyTokens.cs` y `.Designer.cs` | Crear | Generados por EF | 3 |
| `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs` | Modificar | Generado por EF | 3 |
| `test/Aurora.Coinly.ArchitectureTests/InfrastructureLayerTests.cs` | Crear | Comprueba el token en el modelo | 3 |
| 13 endpoints de `src/Aurora.Coinly.Api/Endpoints/` (lista en la tarea) | Modificar | Declaran el 409 | 4 |
| `.claude/rules/architecture-tests.md` | Modificar | Test del modelo de EF | 5 |
| `.claude/rules/concurrency.md` | Modificar | Agregados protegidos, comportamiento común y huecos que quedan | 5 |
| `.claude/rules/ef-core-queries.md` | Modificar | Quién traduce el conflicto | 5 |
| `.claude/skills/create-feature/SKILL.md` | Modificar | Pipeline con el decorador nuevo | 5 |
| `.claude/skills/create-feature/references/endpoint.md` | Modificar | Cuándo declarar el 409 | 5 |
| `CLAUDE.md` | Modificar | Pipeline, regla del modelo e índice de rules | 5 |

`architecture-tests.md` no estaba en la lista de documentos del spec: se añade porque la tarea 3 crea un fichero de tests en ese proyecto.

## Tareas

### Tarea 1: comportamiento común para los conflictos

**Skill:** `create-feature`

**Ficheros:**
- Crear: `src/Aurora.Coinly.Application/Abstractions/Data/ConcurrencyErrors.cs`
- Crear: `src/Aurora.Coinly.Application/Abstractions/Behaviors/ConcurrencyBehavior.cs`
- Modificar: `src/Aurora.Coinly.Application/DependencyInjection.cs`
- Test, crear: `test/Aurora.Coinly.Application.UnitTests/Abstractions/Behaviors/ConcurrencyBehaviorTests.cs`

- [x] Escribir los tests que fallan

`test/Aurora.Coinly.Application.UnitTests/Abstractions/Behaviors/ConcurrencyBehaviorTests.cs`:

```csharp
using Aurora.Coinly.Application.Abstractions.Behaviors;
using Aurora.Coinly.Application.Abstractions.Messaging;
using Aurora.Coinly.Application.Categories.CreateSubcategory;
using Aurora.Coinly.Application.Transactions.Discard;
using NSubstitute.ExceptionExtensions;

namespace Aurora.Coinly.Application.UnitTests.Abstractions.Behaviors;

public sealed class ConcurrencyBehaviorTests
{
    private static readonly DiscardTransactionCommand Command = new(Guid.NewGuid());
    private static readonly CreateSubcategoryCommand CommandWithResponse = new(Guid.NewGuid(), "Fuel", BudgetType.Variable);

    private readonly ICommandHandler<DiscardTransactionCommand> _innerHandler =
        Substitute.For<ICommandHandler<DiscardTransactionCommand>>();

    private readonly ICommandHandler<CreateSubcategoryCommand, Guid> _innerHandlerWithResponse =
        Substitute.For<ICommandHandler<CreateSubcategoryCommand, Guid>>();

    private readonly ConcurrencyBehavior.CommandBaseHandler<DiscardTransactionCommand> _behavior;
    private readonly ConcurrencyBehavior.CommandHandler<CreateSubcategoryCommand, Guid> _behaviorWithResponse;

    public ConcurrencyBehaviorTests()
    {
        _behavior = new(_innerHandler);
        _behaviorWithResponse = new(_innerHandlerWithResponse);
    }

    [Fact]
    public async Task Should_ReturnConcurrentUpdateError_When_CommandConflicts()
    {
        // Arrange
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        Result result = await _behavior.Handle(Command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ConcurrencyErrors.ConcurrentUpdate);
    }

    [Fact]
    public async Task Should_ReturnConcurrentUpdateError_When_CommandWithResponseConflicts()
    {
        // Arrange
        _innerHandlerWithResponse
            .Handle(CommandWithResponse, Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        Result<Guid> result = await _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ConcurrencyErrors.ConcurrentUpdate);
    }

    [Fact]
    public async Task Should_ReturnHandlerResult_When_CommandDoesNotConflict()
    {
        // Arrange
        Result expected = Result.Fail(TransactionErrors.NotPlanned);
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).Returns(expected);

        // Act
        Result result = await _behavior.Handle(Command, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Should_ReturnHandlerResult_When_CommandWithResponseDoesNotConflict()
    {
        // Arrange
        Result<Guid> expected = Result.Ok(Guid.NewGuid());
        _innerHandlerWithResponse.Handle(CommandWithResponse, Arg.Any<CancellationToken>()).Returns(expected);

        // Act
        Result<Guid> result = await _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expected);
    }

    // DbUpdateException is the base class: a unique index violation isn't a concurrent update
    [Fact]
    public async Task Should_Throw_When_CommandFailsForAnotherReason()
    {
        // Arrange
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).ThrowsAsync(new DbUpdateException());

        // Act
        Func<Task> act = () => _behavior.Handle(Command, CancellationToken.None);

        // Assert
        await act.Should().ThrowExactlyAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Should_Throw_When_CommandWithResponseFailsForAnotherReason()
    {
        // Arrange
        _innerHandlerWithResponse
            .Handle(CommandWithResponse, Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateException());

        // Act
        Func<Task> act = () => _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        await act.Should().ThrowExactlyAsync<DbUpdateException>();
    }
}
```

- [x] Crear el error y un comportamiento que todavía no captura nada, para que compile

`src/Aurora.Coinly.Application/Abstractions/Data/ConcurrencyErrors.cs`:

```csharp
namespace Aurora.Coinly.Application.Abstractions.Data;

public static class ConcurrencyErrors
{
    public static readonly BaseError ConcurrentUpdate = BaseError.Conflict(
        "Concurrency.ConcurrentUpdate",
        "The data was modified by another request. Reload it and try again.");
}
```

`src/Aurora.Coinly.Application/Abstractions/Behaviors/ConcurrencyBehavior.cs` (provisional):

```csharp
namespace Aurora.Coinly.Application.Abstractions.Behaviors;

internal static class ConcurrencyBehavior
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken) => await innerHandler.Handle(command, cancellationToken);
    }

    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(
            TCommand command,
            CancellationToken cancellationToken) => await innerHandler.Handle(command, cancellationToken);
    }
}
```

- [x] Verlo fallar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.Application.UnitTests --no-build --filter-class "Aurora.Coinly.Application.UnitTests.Abstractions.Behaviors.ConcurrencyBehaviorTests"`. Fallan 2 de 6, los dos `Should_ReturnConcurrentUpdateError_*`, con `DbUpdateConcurrencyException`.
- [x] Implementar

`src/Aurora.Coinly.Application/Abstractions/Behaviors/ConcurrencyBehavior.cs`:

```csharp
namespace Aurora.Coinly.Application.Abstractions.Behaviors;

// Innermost decorator: the row changed between the handler's read and its write (xmin changed), so
// nothing was saved. It never retries: repeating a transfer sent twice would move the money twice.
// A handler that needs another answer catches the exception itself, as RefreshTokenHandler does.
internal static class ConcurrencyBehavior
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail<TResponse>(ConcurrencyErrors.ConcurrentUpdate);
            }
        }
    }

    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail(ConcurrencyErrors.ConcurrentUpdate);
            }
        }
    }
}
```

Se registra antes que `ValidationBehavior`: Scrutor envuelve en el orden de registro, así que el primero queda pegado al handler.

`src/Aurora.Coinly.Application/DependencyInjection.cs`:

```diff
@@
     private static IServiceCollection AddBehaviors(this IServiceCollection services)
     {
+        services.Decorate(typeof(ICommandHandler<,>), typeof(ConcurrencyBehavior.CommandHandler<,>));
+        services.Decorate(typeof(ICommandHandler<>), typeof(ConcurrencyBehavior.CommandBaseHandler<>));
+
         services.Decorate(typeof(IQueryHandler<,>), typeof(ValidationBehavior.QueryHandler<,>));
         services.Decorate(typeof(ICommandHandler<,>), typeof(ValidationBehavior.CommandHandler<,>));
```

- [x] Verlo pasar con los mismos comandos: 6 de 6
- [x] `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build`
- [x] Commit: `Return a conflict when another request changed the same data` con los cuatro ficheros y este plan

### Tarea 2: el perfil usa el error común

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Application/Users/UpdateUser/UpdateUserHandler.cs`
- Modificar: `src/Aurora.Coinly.Domain/Users/UserErrors.cs`

Sin test nuevo: el conflicto lo cubre ahora `ConcurrencyBehaviorTests`. `RefreshTokenHandler` y `ChangePasswordHandler` conservan su `catch`, porque su respuesta es otra.

- [x] Quitar el `catch` y el error que deja de usarse

`src/Aurora.Coinly.Application/Users/UpdateUser/UpdateUserHandler.cs`:

```diff
@@
         }
 
-        try
-        {
-            await dbContext.SaveChangesAsync(cancellationToken);
-        }
-        catch (DbUpdateConcurrencyException)
-        {
-            return Result.Fail(UserErrors.ConcurrentUpdate);
-        }
+        await dbContext.SaveChangesAsync(cancellationToken);
 
         return Result.Ok();
```

`src/Aurora.Coinly.Domain/Users/UserErrors.cs`:

```diff
@@
         "User.Inactive",
         "Cannot perform this operation on an inactive user");
-
-    public static readonly BaseError ConcurrentUpdate = BaseError.Conflict(
-        "User.ConcurrentUpdate",
-        "The user was modified by another request. Try again.");
 }
```

- [x] `grep -rn "UserErrors.ConcurrentUpdate" src test --include=*.cs` no devuelve nada
- [x] `dotnet build "Aurora Coinly.slnx"` y `dotnet test "Aurora Coinly.slnx" --no-build`
- [x] Commit: `Use the common conflict error when updating the profile` con los dos ficheros y este plan

### Tarea 3: token de concurrencia en wallets y transacciones

**Skill:** `domain-entity`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs`
- Modificar: `src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs`
- Crear (generados): `src/Aurora.Coinly.Infrastructure/Database/Migrations/<fecha>_AddConcurrencyTokens.cs` y `<fecha>_AddConcurrencyTokens.Designer.cs`
- Modificar (generado): `src/Aurora.Coinly.Infrastructure/Database/Migrations/ApplicationDbContextModelSnapshot.cs`
- Test, crear: `test/Aurora.Coinly.ArchitectureTests/InfrastructureLayerTests.cs`

- [x] Escribir el test que falla

`test/Aurora.Coinly.ArchitectureTests/InfrastructureLayerTests.cs`:

```csharp
using Aurora.Coinly.Domain.Transactions;
using Aurora.Coinly.Domain.Users;
using Aurora.Coinly.Domain.Wallets;
using Aurora.Coinly.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace Aurora.Coinly.ArchitectureTests;

public class InfrastructureLayerTests : BaseTest
{
    private const string ConcurrencyTokenColumn = "xmin";

    public static TheoryData<Type> ConcurrencyProtectedEntities =>
    [
        typeof(Transaction),
        typeof(User),
        typeof(UserToken),
        typeof(Wallet)
    ];

    // Without the token two simultaneous operations overwrite each other, and no other test notices.
    [Theory]
    [MemberData(nameof(ConcurrencyProtectedEntities))]
    public void Entity_Should_HaveConcurrencyToken(Type entity)
    {
        // Building the model doesn't open a connection.
        DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql()
            .Options;

        using var dbContext = new ApplicationDbContext(options);

        IEntityType? entityType = dbContext.Model.FindEntityType(entity);

        entityType.ShouldNotBeNull();
        entityType
            .GetProperties()
            .Where(property => property.IsConcurrencyToken)
            .Select(property => property.GetColumnName())
            .ShouldBe([ConcurrencyTokenColumn]);
    }
}
```

- [x] Verlo fallar: `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build --filter-class "Aurora.Coinly.ArchitectureTests.InfrastructureLayerTests"`. Fallan 2 de 4, `Transaction` y `Wallet`: se espera `["xmin"]` y la lista está vacía.
- [x] Implementar

`src/Aurora.Coinly.Infrastructure/Configurations/WalletConfiguration.cs`:

```diff
@@
 
+        builder.HasXminConcurrencyToken();
+
         builder.Property(x => x.Name).HasMaxLength(Wallet.MaxNameLength);
```

`src/Aurora.Coinly.Infrastructure/Configurations/TransactionConfiguration.cs`:

```diff
@@
 
+        builder.HasXminConcurrencyToken();
+
         builder.Property(x => x.Description).HasMaxLength(Transaction.MaxDescriptionLength);
```

- [x] `dotnet build "Aurora Coinly.slnx"` y generar la migración: `dotnet ef migrations add AddConcurrencyTokens --no-build --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output-dir Database/Migrations`
- [x] Revisarla: `Up` solo tiene dos `AddColumn<uint>` de `xmin` (`wallets` y `transactions`) y `Down` sus dos `DropColumn`. Si trae algo más, para.
- [x] `dotnet build "Aurora Coinly.slnx"` y comprobar que el SQL no toca ninguna tabla: `dotnet ef migrations script InitialMigration AddConcurrencyTokens --no-build --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` solo contiene el `INSERT` en `coinly."__EFMigrationsHistory"`, y `dotnet ef migrations script AddConcurrencyTokens InitialMigration --no-build --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` solo su `DELETE`.
- [x] Ver pasar el test con los mismos comandos: 4 de 4
- [x] `dotnet ef migrations has-pending-model-changes --no-build --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api` dice que no hay cambios
- [x] Commit: `Protect wallets and transactions from concurrent updates` con las dos configuraciones, los dos ficheros de la migración, el snapshot, el test y este plan

### Tarea 4: los endpoints declaran el 409

**Skill:** `create-feature`

**Ficheros:**
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/CreateTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/ConfirmTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/PayTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/UpdateTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/VoidTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/UndoTransactionPayment.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Transactions/DiscardTransaction.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/UpdateWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/AdjustWalletBalance.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/TransferBetweenWallets.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/ArchiveWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Wallets/ReactivateWallet.cs`
- Modificar: `src/Aurora.Coinly.Api/Endpoints/Users/UpdateProfile.cs`

Sin test: ningún proyecto comprueba la documentación de los endpoints. Se verifica en Swagger al final.

- [x] En los 13 ficheros, añadir la línea justo antes del 500. El cambio es idéntico en todos:

```diff
+            .Produces<ProblemDetails>(StatusCodes.Status409Conflict)
             .Produces<ProblemDetails>(StatusCodes.Status500InternalServerError);
```

- [x] `grep -rl "Status409Conflict" src/Aurora.Coinly.Api/Endpoints/{Transactions,Wallets,Users} | wc -l` devuelve 13
- [x] `dotnet build "Aurora Coinly.slnx"` y `dotnet test test/Aurora.Coinly.ArchitectureTests --no-build`
- [x] Commit: `Document the conflict response of wallets and transactions` con los 13 ficheros y este plan

### Tarea 5: documentación

**Skill:** —

**Ficheros:**
- Modificar: `.claude/rules/architecture-tests.md`
- Modificar: `.claude/rules/concurrency.md`
- Modificar: `.claude/rules/ef-core-queries.md`
- Modificar: `.claude/skills/create-feature/SKILL.md`
- Modificar: `.claude/skills/create-feature/references/endpoint.md`
- Modificar: `CLAUDE.md`

- [x] Aplicar los cambios

`.claude/rules/architecture-tests.md`:

```diff
@@
 
-Stack: xUnit **v3** + NetArchTest.Rules 1.3.2 + Shouldly (**not** AwesomeAssertions — that stays in the unit test projects). One file per layer: `DomainLayerTests`, `ApplicationLayerTests`, `ApiLayerTests`, plus `LayerDependencyTests` for the inter-assembly rules. The project references only `Aurora.Coinly.Api`; `BaseTest` exposes the four assemblies.
+Stack: xUnit **v3** + NetArchTest.Rules 1.3.2 + Shouldly (**not** AwesomeAssertions — that stays in the unit test projects). One file per layer: `DomainLayerTests`, `ApplicationLayerTests`, `InfrastructureLayerTests`, `ApiLayerTests`, plus `LayerDependencyTests` for the inter-assembly rules. The project references only `Aurora.Coinly.Api`; `BaseTest` exposes the four assemblies.
 
@@
 
+`InfrastructureLayerTests` builds the EF model, without a connection, and checks that each entity in `ConcurrencyProtectedEntities` has the `xmin` token. See `concurrency.md`.
+
 The selectors see `BaseEntity` subclasses, `IDomainEvent` implementations, public static `*Errors` classes, `IValueObject` implementations, `ICommand*`/`IQuery*` implementations, `AbstractValidator<>` subclasses, `IDomainEventHandler<>` implementations and `IBaseEndpoint` implementations. `BaseEntity` subclasses include the ones that inherit it through the abstract `RecurringAmount`, which is not selected itself. Child entities (`WalletHistory`, `AmountVersion`) and models are not checked.
```

`.claude/rules/concurrency.md`:

```diff
@@
 
-- `HasXminConcurrencyToken()` (`Infrastructure/Database/ConcurrencyTokenExtensions.cs`) maps a shadow `uint Version` property to PostgreSQL's `xmin` system column with `IsRowVersion()`. It adds no column: only the model snapshot changes.
-- Only `User` and `UserToken` call it today.
+- `HasXminConcurrencyToken()` (`Infrastructure/Database/ConcurrencyTokenExtensions.cs`) maps a shadow `uint Version` property to PostgreSQL's `xmin` system column with `IsRowVersion()`. It adds no column, but the snapshot changes, so it still needs a migration: EF generates `AddColumn` for `xmin`, and Npgsql skips it.
+- `Wallet`, `Transaction`, `User` and `UserToken` call it. `InfrastructureLayerTests` (architecture tests) checks the four: add there any new one.
 - When the row changed between the read and the write, `SaveChangesAsync` throws `DbUpdateConcurrencyException` and saves nothing.
@@
 
-## The handler translates the conflict
+## The pipeline translates the conflict
 
-No shared behavior maps persistence exceptions, so an entity that gets the token needs a `catch (DbUpdateConcurrencyException)` in **every** handler that saves it, including the ones the outbox job runs. A missing one surfaces as a 500.
+`ConcurrencyBehavior` (`Application/Abstractions/Behaviors`) is the innermost decorator of every command handler. It turns `DbUpdateConcurrencyException` into `ConcurrencyErrors.ConcurrentUpdate` (409, `Concurrency.ConcurrentUpdate`), so a handler needs no `catch` and an entity gets protected just by calling `HasXminConcurrencyToken()`. An endpoint whose command updates or deletes one of these entities declares the 409.
+
+- **It never retries, and neither should the client on its own.** Two transfers sent by a double click would both succeed. The client reloads the data and the person decides.
+- The whole row is guarded, so renaming a wallet while a payment uses it also conflicts. That is accepted.
+- Of two identical simultaneous requests, the second gets the 409, or the domain error (`Transaction.IsVoided`, 400) if it read after the first one saved.
+- A handler catches the exception itself only when the common answer would be wrong:
 
@@
 | `ChangePasswordHandler` | `AuthenticationErrors.ConcurrentSessionChange` (409) |
-| `UpdateUserHandler` | `UserErrors.ConcurrentUpdate` (409) |
-
-The default answer is a `BaseError.Conflict` from the aggregate's `{Entity}Errors` asking the client to retry. Return something else only when a 409 would be wrong, as in Refresh.
-
-A third aggregate with the token is the moment to replace the `catch` blocks with a command behavior instead of copying them. That changes the pipeline, so it goes through `spec`.
 
@@
 
-`Wallet`, `Transaction`, `Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. It matters most in `Wallet`, whose balance is read, changed in memory and written back. Two simultaneous operations on the same wallet (two transfers, two payments) can lose one update, leaving a balance its `WalletHistory` doesn't explain. In `Transaction`, voiding or undoing the same payment twice at once can put the money back twice. Keep it in mind when adding an operation that moves money, and don't describe the balance as safe under concurrency. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other.
+`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `Category` and `PaymentMethod` have no concurrency token: the last write wins. None of them moves money. Creating two budgets for the same subcategory at once can leave both in the same months, because the overlap is only checked in memory: queries show both, and the spending goes to one of them. The person fixes it by deleting the other. Archiving a wallet while a payment method that uses it is created can leave that method active, because creating it doesn't write the wallet: it can't pay, and reactivating the wallet fixes it.
+
+The token doesn't detect the same creation sent twice in a row (there is no idempotency key), nor an edit made from data read long ago (the client doesn't send a version).
```

`.claude/rules/ef-core-queries.md`:

```diff
@@
 - **Guid keys are assigned by the domain, never by EF.** `ApplicationDbContext.OnModelCreating` sets every Guid primary key to `ValueGenerated.Never`, so a new child appended to a tracked aggregate (`user.IssueToken`, `wallet` history entries, the amounts of a budget) is tracked as `Added` and inserted on save, with no explicit `Add`. The flip side: every entity must assign its own key (`Guid.NewGuid()` in the constructor or factory, as `BaseEntity` subclasses, `WalletHistory`, `AmountVersion` and `UserToken` do). A new entity that leaves its key unset is inserted with `Guid.Empty`, and the second one fails with a primary key violation.
-- **Optimistic concurrency uses PostgreSQL's `xmin`**, and a handler that saves an entity with that token catches `DbUpdateConcurrencyException`. See `concurrency.md`.
+- **Optimistic concurrency uses PostgreSQL's `xmin`**, and `ConcurrencyBehavior` turns the conflict into a 409. See `concurrency.md`.
 - **Any entity assigned to a navigation property on a tracked aggregate must itself be tracked.** Loading it with `AsNoTracking()` makes EF treat it as `Added` and try to insert it again (duplicate key). Entities read only for their `Id` can stay `AsNoTracking()`.
```

`.claude/skills/create-feature/SKILL.md`:

```diff
@@
 ```
-LoggingBehavior → PerformanceBehavior → ValidationBehavior → handler      (commands and queries)
+LoggingBehavior → PerformanceBehavior → ValidationBehavior → ConcurrencyBehavior → handler      (commands)
+LoggingBehavior → PerformanceBehavior → ValidationBehavior → handler                            (queries)
 ```
 
-Logging wraps validation so the log captures the full round-trip, including validation failures. `PerformanceBehavior` sits between them and logs a `Warning` for any request over 500 ms, measured in a `finally` so a request that throws is reported too. A failed validation returns a `ValidationError` (400 with an `errors` extension) without reaching the handler. `LoggingBehavior` logs a failure as `Warning` with its error code, and as `Error` only for `BaseErrorType.Failure`; expected outcomes (validation, not found, conflict, unauthorized) are not faults.
+Logging wraps validation so the log captures the full round-trip, including validation failures. `PerformanceBehavior` sits between them and logs a `Warning` for any request over 500 ms, measured in a `finally` so a request that throws is reported too. A failed validation returns a `ValidationError` (400 with an `errors` extension) without reaching the handler. `ConcurrencyBehavior` returns `ConcurrencyErrors.ConcurrentUpdate` (409) when another request changed the same row first, so handlers don't catch `DbUpdateConcurrencyException`; see `.claude/rules/concurrency.md`. `LoggingBehavior` logs a failure as `Warning` with its error code, and as `Error` only for `BaseErrorType.Failure`; expected outcomes (validation, not found, conflict, unauthorized) are not faults.
```

`.claude/skills/create-feature/references/endpoint.md`:

```diff
@@
 5. No manual validation — the validator runs in the pipeline.
-6. Declare the status codes the route can produce so the OpenAPI document matches reality: the success code with `.Produces(...)`, each error the handler can return with `.Produces<ProblemDetails>(...)` (`Validation` → 400, `NotFound` → 404, `Conflict` → 409, see `ApiResponses.GetStatusCodeFromError`), and always 500.
+6. Declare the status codes the route can produce so the OpenAPI document matches reality: the success code with `.Produces(...)`, each error the handler can return with `.Produces<ProblemDetails>(...)` (`Validation` → 400, `NotFound` → 404, `Conflict` → 409, see `ApiResponses.GetStatusCodeFromError`), and always 500. A command that updates or deletes a wallet, a transaction or a user also declares the 409 of a concurrent update.
 7. A new feature gets its tag constant in `Endpoints/EndpointTags.cs`.
```

`CLAUDE.md`:

```diff
@@
 - Custom messaging abstractions in `Application/Abstractions/Messaging`: `ICommand`, `ICommand<TResponse>`, `IQuery<TResponse>`, `ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `IDomainEventHandler<>`, `IDomainEventsDispatcher`.
-- Handlers are auto-registered via Scrutor assembly scanning (`Application/DependencyInjection.cs`) and decorated, outermost first, with `LoggingBehavior`, `PerformanceBehavior` (warns over 500 ms) and `ValidationBehavior` (runs FluentValidation validators, for commands and queries).
+- Handlers are auto-registered via Scrutor assembly scanning (`Application/DependencyInjection.cs`) and decorated, outermost first, with `LoggingBehavior`, `PerformanceBehavior` (warns over 500 ms), `ValidationBehavior` (runs FluentValidation validators, for commands and queries) and `ConcurrencyBehavior` (commands only: a concurrent update of the same row is a 409).
 - Endpoints implement `IBaseEndpoint.MapEndpoint`, are discovered by reflection (`BaseEndpointExtensions`), and inject the handler interface directly (e.g. `ICommandHandler<CreateWalletCommand, Guid>`). Endpoints map an API request record → command, call `handler.Handle`, and convert with `result.Match(onSuccess, ApiResponses.Problem)`.
@@
 - Errors: a public static class in Domain is an `XxxErrors` class, and it exposes only `static readonly BaseError` fields whose code starts with `Xxx.`, or static methods returning `BaseError` for parameterized errors. No enums in `Domain.Shared`.
+- EF model: `Wallet`, `Transaction`, `User` and `UserToken` have the `xmin` concurrency token.
 
@@
 | `ef-core-queries.md` | `UserId` ownership filter, several queries in one handler, query shape, raw SQL, tracking and `Update()`, pagination |
-| `concurrency.md` | `xmin` concurrency token, translating conflicts in the handler, aggregates still unprotected |
+| `concurrency.md` | `xmin` concurrency token, the behavior that translates conflicts, aggregates still unprotected |
 | `authentication.md` | Refresh token hashing and rotation, filtered token includes, 401 vs 400, rate limit, known gaps |
```

- [x] `grep -rn "UserErrors.ConcurrentUpdate" .claude CLAUDE.md README.md` no devuelve nada
- [x] Commit: `Document the concurrency protection` con los seis ficheros y este plan

## Verificación final

- [x] `dotnet test "Aurora Coinly.slnx"` sale con 0 (854 tests: 844 más los 10 nuevos)
- [x] `dotnet ef migrations has-pending-model-changes --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api`
- [x] Agente `code-reviewer`, con este plan, el spec y lo que queda fuera de alcance
- [x] Verificación manual, con Git Bash, Node y Docker. Cambia `<temp>` por la carpeta temporal de la sesión, en formato `C:/...`; nada de esto se commitea.

**1. Guardar el script** en `<temp>/race.mjs`:

```js
// Lanza operaciones simultáneas contra la API y cuenta las respuestas.
// Uso: node race.mjs <url base con /api/v1/coinly> <email> <contraseña>
const [base, email, password] = process.argv.slice(2);
const ROUNDS = 15;
const PARALLEL = 6;
let token = '';
let failures = 0;

async function send(method, path, body) {
  const response = await fetch(`${base}/${path}`, {
    method,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  const text = await response.text();
  return { status: response.status, body: text ? JSON.parse(text) : null };
}

async function must(method, path, body) {
  const result = await send(method, path, body);
  if (result.status >= 300) {
    throw new Error(`${method} ${path}: ${result.status} ${JSON.stringify(result.body)}`);
  }
  return result.body;
}

const today = new Date().toISOString().slice(0, 10);
const look = { icon: 'wallet', color: '#1E88E5', notes: null };
const isSuccess = result => result.status < 300;

function report(name, results, problems) {
  const tally = {};
  for (const { status, body } of results) {
    const key = isSuccess({ status }) ? `${status}` : `${status} ${body?.title?.match(/a (\S+) failure/)?.[1] ?? ''}`;
    tally[key] = (tally[key] ?? 0) + 1;
  }
  const serverErrors = results.filter(x => x.status >= 500).length;
  if (serverErrors > 0) problems.push(`${serverErrors} respuestas 5xx`);
  failures += problems.length;
  console.log(`${problems.length === 0 ? 'BIEN ' : 'FALLO'} ${name}`, tally, problems.join('; '));
}

token = (await must('POST', 'auth/login', { email, password })).accessToken;

const newWallet = (name, amount) => must('POST', 'wallets', {
  name, currencyCode: 'USD', amount, type: 'Daily', purpose: null, allowNegative: true, openedOn: today, ...look
});
const a = await newWallet('Race A', 1000);
const b = await newWallet('Race B', 1000);
const categoryId = await must('POST', 'categories', {
  name: 'Race', type: 'Expense', ...look, subcategories: [{ name: 'Race', budgetType: 'Variable' }]
});
const subcategoryId = (await must('GET', `categories/${categoryId}`)).subcategories[0].subcategoryId;
const methodId = await must('POST', 'methods', {
  name: 'Race credit', isDefault: false, type: 'Credit', walletId: null, statementCutoffDay: 20, suggestedPaymentDay: 5, notes: null
});
const newPurchase = () => must('POST', 'transactions', {
  type: 'Expense', subcategoryId, paymentMethodId: methodId, walletId: null, description: 'Race',
  transactionDate: today, currencyCode: 'USD', amount: 10, notes: null
});
const pay = id => send('PUT', 'transactions/pay', { transactionIds: [id], walletId: a, paymentDate: today });
const parallel = action => Promise.all(Array.from({ length: PARALLEL }, (_, index) => action(index)));

// El mismo pago deshecho, o la misma transacción anulada, varias veces a la vez: solo una puede valer.
for (const [name, path, body] of [
  ['deshacer el mismo pago', 'undopayment', { undoneOn: today }],
  ['anular la misma transacción', 'void', { voidedOn: today }]
]) {
  const all = [];
  let repeated = 0;
  for (let round = 0; round < ROUNDS; round++) {
    const id = await newPurchase();
    if (!isSuccess(await pay(id))) throw new Error('No se pudo pagar');
    const results = await parallel(() => send('PUT', `transactions/${id}/${path}`, body));
    if (results.filter(isSuccess).length !== 1) repeated++;
    all.push(...results);
  }
  report(name, all, repeated > 0 ? [`${repeated} de ${ROUNDS} rondas sin un único éxito`] : []);
}

// Transferencias en los dos sentidos: buscan también interbloqueos.
const transfers = [];
for (let round = 0; round < ROUNDS; round++) {
  transfers.push(...await parallel(index => send('POST', 'wallets/transfer', {
    sourceWalletId: index % 2 ? a : b, destinationWalletId: index % 2 ? b : a, amount: 1, transferredOn: today
  })));
}
report('transferencias cruzadas', transfers, []);

// Pagos distintos desde el mismo wallet: el rechazado tiene que seguir pendiente.
const payments = [];
let wrongStatus = 0;
for (let round = 0; round < ROUNDS; round++) {
  const ids = [];
  for (let index = 0; index < PARALLEL; index++) ids.push(await newPurchase());
  const results = await parallel(index => pay(ids[index]));
  for (let index = 0; index < PARALLEL; index++) {
    const { status } = await must('GET', `transactions/${ids[index]}`);
    if (status !== (isSuccess(results[index]) ? 'Paid' : 'Pending')) wrongStatus++;
  }
  payments.push(...results);
}
report('pagos desde el mismo wallet', payments, wrongStatus > 0 ? [`${wrongStatus} con un estado que no toca`] : []);

process.exitCode = failures > 0 ? 1 : 0;
```

**2. Compilar las dos versiones**, la anterior y la de la rama:

```bash
git worktree add --detach "<temp>/old-src" origin/staging
dotnet build "<temp>/old-src/src/Aurora.Coinly.Api" -o "<temp>/old"
git worktree remove --force "<temp>/old-src"
dotnet build src/Aurora.Coinly.Api -o "<temp>/new"
```

**3. Levantar una base desechable:**

```bash
docker run -d --name coinly-race -e POSTGRES_PASSWORD=check -e POSTGRES_DB=old -p 127.0.0.1:55433:5432 postgres:17
until docker exec coinly-race pg_isready -U postgres -d old -h 127.0.0.1; do sleep 1; done
docker exec coinly-race createdb -U postgres new
```

**4. Guardar en `<temp>/race.sh`** y ejecutar `bash "<temp>/race.sh" old` y después `bash "<temp>/race.sh" new`. Las claves son de prueba y solo sirven para esa base:

```bash
V=$1
cd "<temp>/$V"
env ASPNETCORE_ENVIRONMENT=Staging ASPNETCORE_URLS=http://127.0.0.1:5098 \
  "ConnectionStrings__AuroraCoinlyConnection=Host=127.0.0.1;Port=55433;Database=$V;Username=postgres;Password=check" \
  Jwt__Key=0123456789012345678901234567890123456789 Jwt__Issuer=race Jwt__Audience=race \
  Jwt__LifeTimeInMinutes=60 Jwt__RefreshTokenExpirationDays=1 \
  Outbox__IntervalInSeconds=60 Outbox__BatchSize=10 \
  Bootstrap__FirstUserEmail=race@example.com 'Bootstrap__FirstUserPassword=Race-Pass123!' \
  dotnet Aurora.Coinly.Api.dll > "<temp>/$V.log" 2>&1 &
P=$!
until curl -s -o /dev/null http://127.0.0.1:5098/alive; do sleep 1; done
node "<temp>/race.mjs" http://127.0.0.1:5098/api/v1/coinly race@example.com 'Race-Pass123!'
echo "salida: $?"
docker exec coinly-race psql -U postgres -d "$V" -c "select w.name, w.balance, sum(h.amount) as history from coinly.wallets w join coinly.wallet_history h on h.wallet_id = w.id group by w.id order by w.name"
curl -s http://127.0.0.1:5098/swagger/v1/swagger.json | node -e "let s='';process.stdin.on('data',d=>s+=d).on('end',()=>{let n=0;for(const [p,o] of Object.entries(JSON.parse(s).paths))for(const x of Object.values(o))if(/\/(transactions|wallets|users)/.test(p)&&x.responses['409'])n++;console.log('endpoints con 409:',n)})"
grep -cE "deadlock|40P01" "<temp>/$V.log"
kill $P
```

| Comprobación | `old` | `new` | Criterio del spec |
|---|---|---|---|
| Deshacer el mismo pago, 15 rondas de 6 peticiones | FALLO: el dinero vuelve varias veces | BIEN: 15 éxitos; el resto, 409 o 400 | 1 |
| Anular la misma transacción, igual | FALLO | BIEN: 15 éxitos; el resto, 409 o 400 | 1 |
| Transferencias cruzadas y pagos del mismo wallet | Todas con éxito, pero el saldo no cuadra | BIEN: éxitos y 409, ningún 5xx | 2 |
| Saldo e historial de `Race A` y `Race B` | Distintos | Iguales | 3 |
| Crear los datos y pagar una sola vez cada compra | Funciona | Funciona igual | 5 |
| `salida` | 1 | 0 | — |
| Endpoints con 409 | 0 | 13 | — |
| Interbloqueos en el log | 0 | 0 | — |

El número exacto de éxitos en transferencias y pagos varía en cada ejecución. El criterio 4 lo cubren el registro del comportamiento para todos los comandos (tarea 1) y el test del modelo (tarea 3).

**5. Limpiar:** `docker rm -f -v coinly-race` y borrar de `<temp>` lo creado.

Al terminar, avisar a la sesión de la web del 409 `Concurrency.ConcurrentUpdate`, de que desaparece `User.ConcurrentUpdate` y de que no debe enviar a la vez varias operaciones sobre el mismo wallet, porque se rechazarían entre sí.
