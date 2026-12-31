# Operaciones simultáneas en wallets y transacciones — Diseño

**Fecha:** 2026-12-30
**Estado:** Implementado
**Tickets:** —
**Rama:** `feature/wallet-concurrency` · **PR:** #20
**Plan:** `docs/changes/2026-12-30-wallet-concurrency/plan.md`

## 1. Contexto y problema

Cada operación que mueve dinero lee el wallet, calcula el saldo nuevo en memoria (`src/Aurora.Coinly.Domain/Wallets/Wallet.cs:356`) y lo guarda con un `UPDATE` que no comprueba si la fila cambió entretanto. Si dos peticiones se cruzan, gana la última que guarda:

- **Deshacer o anular dos veces a la vez** la misma transacción: las dos la leen como pagada, las dos pasan la validación y el dinero vuelve dos veces en el historial (`src/Aurora.Coinly.Application/Transactions/UndoPayment/UndoTransactionPaymentHandler.cs:34`).
- **Dos operaciones a la vez sobre un wallet**, como dos transferencias o dos pagos: una actualización del saldo se pierde, y el saldo deja de coincidir con la suma de su historial (`src/Aurora.Coinly.Application/Wallets/Transfer/TransferBetweenWalletsHandler.cs:44`).

Basta un doble clic o un reintento de la web para provocarlo. Los specs de [métodos de pago](../../features/2026-002-payment-method-redesign/payment-method-redesign.design.md), [wallets](../../features/2026-003-wallet-redesign/wallet-redesign.design.md), [transacciones](../../features/2026-004-transaction-redesign/transaction-redesign.design.md) y [presupuestos](../../features/2026-005-budget-redesign/budget-redesign.design.md) aceptaron el riesgo, y los tres últimos lo remiten a un spec propio, antes de lanzar Coinly 2.0. Es este.

`User` y `UserToken` ya están protegidos con el token `xmin` de PostgreSQL, y cada handler que los guarda captura el conflicto por su cuenta. `.claude/rules/concurrency.md` pide que, al llegar el tercer agregado protegido, esos `catch` se sustituyan por un comportamiento común del pipeline de comandos.

## 2. Objetivo y criterios de éxito

Si dos operaciones simultáneas cambian el mismo wallet o la misma transacción, solo una se guarda. Está terminado cuando:

1. De dos peticiones simultáneas para deshacer el mismo pago, o para anular la misma transacción, solo una tiene éxito y el dinero vuelve una sola vez.
2. Si dos operaciones que leyeron el mismo saldo de un wallet intentan guardarlo, la segunda responde 409 y no guarda nada: ni saldo, ni historial, ni transacciones.
3. Después de cualquier combinación de operaciones simultáneas, el saldo de cada wallet es la suma de su historial.
4. Un comando nuevo que guarde un wallet o una transacción queda protegido sin escribir código para ello.
5. Sin operaciones simultáneas, la API responde igual que hoy.

## 3. Alcance

**Dentro:**
- Token `xmin` en `Wallet` y `Transaction`, con su migración.
- `ConcurrencyBehavior` en el pipeline de comandos, con un error común.
- Retirada del `catch` de `UpdateUserHandler` y de `UserErrors.ConcurrentUpdate`.
- Respuesta 409 declarada en 13 endpoints.
- Actualización de `CLAUDE.md`, las rules y la skill `create-feature`.

**Fuera de alcance:**
- Token en los demás agregados (`Budget`, `AnnualGoal`, `SavingsContribution`, `ExpectedIncome`, `Category`, `PaymentMethod`): sigue como hueco conocido en `.claude/rules/concurrency.md`. No mueven dinero, y `xmin` no evita dos altas simultáneas, que es su peor caso (un presupuesto duplicado, que se borra a mano).
- Detectar dos altas iguales, una detrás de otra: necesitaría una clave de idempotencia. De momento lo evita la web desactivando el botón.
- Avisar de que se edita con datos antiguos, por ejemplo con dos pestañas abiertas: no se hará en este cambio. Necesitaría enviar la versión al cliente.
- Tratar el 409 en la web: en el repositorio de la web.
- Proyecto de tests de integración: necesita su propio spec.

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | Gana la primera operación que se guarda. La otra recibe un 409 y no guarda nada, tampoco cuando paga varias transacciones a la vez. | `SaveChangesAsync` es atómico y es la única escritura de cada handler. |
| 2 | La API no reintenta por su cuenta. | En un doble clic sobre "transferir", el reintento movería el dinero dos veces. |
| 3 | También da 409 un choque inofensivo, como cambiar el nombre de un wallet mientras se paga con él. | `xmin` protege la fila entera. Distinguir columnas complicaría el diseño para un caso raro. |
| 4 | Ante un 409, la web recarga los datos y avisa, sin reenviar la operación. | La persona decide si todavía hace falta. |
| 5 | El comportamiento se aplica a todos los comandos, justo alrededor del handler. | Protege también los comandos futuros, y `LoggingBehavior` registra el conflicto como `Warning`, igual que otros errores esperados. |
| 6 | Un solo error común, `Concurrency.ConcurrentUpdate`, en vez de uno por agregado. | El comportamiento no sabe qué agregado chocó, y la respuesta para quien llama es la misma. |
| 7 | `UpdateUserHandler` usa el error común y desaparece `User.ConcurrentUpdate`. `RefreshTokenHandler` y `ChangePasswordHandler` conservan su `catch`. | En `Refresh` la respuesta correcta es 401, y en `ChangePassword` el mensaje habla de las sesiones. |
| 8 | Una migración nueva, `AddConcurrencyTokens`. No se rehace `InitialMigration`. | `InitialMigration` ya está aplicada en staging. |
| 9 | Los choques reales se comprueban a mano contra un PostgreSQL desechable. | Los tests de handlers usan un `ICoinlyDbContext` sustituido, que no detecta conflictos, y no hay tests de integración. |
| 10 | La decisión se documenta en `.claude/rules/concurrency.md`, sin ADR. | La rule ya preveía este cambio y es donde se consulta al escribir un handler. |
| 11 | El error vive en Application, no en Domain. | Es de persistencia, no una regla de negocio. `AuthenticationErrors` es el precedente. |
| 12 | Un solo spec, un plan y un PR. | El cambio es pequeño y sus partes no sirven por separado. |

## 5. Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): `xmin` y un comportamiento común** | Ya se usa en el proyecto. No bloquea filas ni cambia los handlers. Protege los comandos futuros | La segunda operación falla y hay que repetirla. Da algún 409 en choques inofensivos |
| B: `xmin` y un `catch` en cada handler | No cambia el pipeline. Cada agregado puede tener su mensaje | Repite el mismo código en 12 handlers. Si uno nuevo lo olvida, responde 500 |
| C: bloquear la fila al leerla (`SELECT ... FOR UPDATE`) | La segunda operación espera y casi nunca falla | Necesita transacciones explícitas, que `ICoinlyDbContext` no ofrece, y SQL a mano en cada lectura. Puede haber interbloqueos entre transferencias cruzadas |

Se eligió A porque los choques serán raros y no compensa bloquear filas en cada operación. Además, en un doble clic simultáneo sobre "transferir", C ejecutaría las dos transferencias, una tras otra; A rechaza la segunda.

## 6. Diseño

### Domain

`Wallet` y `Transaction` no cambian. Sus reglas ya impiden repetir una operación terminada (`TransactionErrors.IsVoided`, `NotPaid`); lo que falta es detectar que otra petición guardó entre la lectura y la escritura.

Se elimina `UserErrors.ConcurrentUpdate` (`Users/UserErrors.cs:25`), que deja de usarse.

### Application

**`Abstractions/Data/ConcurrencyErrors.cs`** (nuevo): clase estática con un error.

| Campo | Tipo | Código | Mensaje |
|---|---|---|---|
| `ConcurrentUpdate` | `BaseError.Conflict` | `Concurrency.ConcurrentUpdate` | `The data was modified by another request. Reload it and try again.` |

**`Abstractions/Behaviors/ConcurrencyBehavior.cs`** (nuevo): clase estática con dos decoradores `internal sealed`, `CommandHandler<TCommand, TResponse>` y `CommandBaseHandler<TCommand>`, con la misma forma que los demás comportamientos. Llaman al handler y convierten `DbUpdateConcurrencyException` en `ConcurrencyErrors.ConcurrentUpdate`. No capturan nada más: cualquier otra excepción, incluida `DbUpdateException`, sigue acabando en un 500.

**`DependencyInjection.cs`**: se registra antes que `ValidationBehavior`, para quedar como el decorador más interno:

```
Comandos:  Logging → Performance → Validation → Concurrency → handler
Consultas: Logging → Performance → Validation → handler
```

Después de un conflicto no se vuelve a guardar con ese contexto: el decorador responde y la petición termina.

**Handlers:**
- Los 12 que cambian wallets o transacciones no se tocan.
- `UpdateUserHandler` pierde su `try`/`catch`.
- `RefreshTokenHandler` y `ChangePasswordHandler` capturan la excepción antes que el decorador, así que responden igual que hoy.

### Infrastructure

`WalletConfiguration` y `TransactionConfiguration` llaman a `builder.HasXminConcurrencyToken()`, después de `HasKey`.

Con eso, cada `UPDATE` o `DELETE` de esas tablas lleva la condición `xmin = <valor leído>`. Si otra operación cambió la fila, no afecta a ninguna y EF lanza `DbUpdateConcurrencyException`, que revierte todo el guardado. La protección alcanza a cada caso porque:

- Todo cambio de saldo escribe la fila del wallet, no solo su historial: `ApplyOperation` cambia `Balance` y añade la operación a la vez.
- Pagar, confirmar, anular y deshacer escriben también la fila de la transacción.
- El saldo y el importe son tipos `OwnsOne` en la misma tabla, así que comparten el token de su fila.

Ninguna consulta materializa estas entidades con SQL propio, así que no hay que seleccionar `xmin` a mano.

### API

Sin cambios de rutas ni de datos. Añaden `.Produces<ProblemDetails>(StatusCodes.Status409Conflict)`:

| Carpeta | Endpoints |
|---|---|
| `Transactions` | `CreateTransaction`, `ConfirmTransaction`, `PayTransaction`, `UpdateTransaction`, `VoidTransaction`, `UndoTransactionPayment`, `DiscardTransaction` |
| `Wallets` | `UpdateWallet`, `AdjustWalletBalance`, `TransferBetweenWallets`, `ArchiveWallet`, `ReactivateWallet` |
| `Users` | `UpdateProfile`, que ya podía devolverlo sin declararlo |

`CreateWallet` y `PlanTransaction` no lo declaran: solo insertan filas nuevas.

### Documentación

- `.claude/rules/concurrency.md`: agregados protegidos, comportamiento común, cuándo un handler conserva su propio `catch` y huecos que quedan.
- `.claude/rules/ef-core-queries.md`: quién captura el conflicto.
- `CLAUDE.md` y `.claude/skills/create-feature/SKILL.md`: el pipeline con el decorador nuevo.
- `.claude/skills/create-feature/references/endpoint.md`: un comando que cambia un agregado con token declara el 409.

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| Otra operación guardó antes el mismo wallet, transacción o usuario | `Concurrency.ConcurrentUpdate` | 409 |
| La misma operación repetida cuando la primera ya terminó | Los de hoy, como `Transaction.IsVoided` o `Transaction.NotPaid` | 400 |
| Refresh simultáneo del mismo token | `Auth.InvalidRefreshToken`, como hoy | 401 |
| Cambio de contraseña mientras cambian las sesiones | `Auth.ConcurrentSessionChange`, como hoy | 409 |
| El recurso no existe o es de otro usuario | `Wallet.NotFound` o `Transaction.NotFound`, como hoy | 404 |

En dos peticiones simultáneas iguales, la segunda puede recibir el 409 o el 400, según leyera antes o después de que la primera guardara. Las dos respuestas son correctas: en ninguna se mueve dinero.

## 8. Datos y migraciones

`AddConcurrencyTokens`, sin cambios de esquema. `xmin` es una columna de sistema que PostgreSQL ya tiene en cada fila, y Npgsql omite su creación. Comprobado generando la migración en una copia temporal: su clase contiene `AddColumn` y `DropColumn` de `xmin`, pero el SQL resultante, al aplicar y al revertir, solo escribe en `__EFMigrationsHistory`.

La migración hace falta igualmente: sin ella el modelo no coincide con el snapshot y la API no arranca. Se aplica sola al arrancar en todos los entornos (ADR 0001) y no afecta a los datos existentes.

## 9. Tests

- **Domain:** sin tests nuevos, porque no cambia ninguna regla.
- **Application** (`Abstractions/Behaviors/ConcurrencyBehaviorTests.cs`), para los dos decoradores:
  - si el handler lanza `DbUpdateConcurrencyException`, devuelve `ConcurrencyErrors.ConcurrentUpdate`;
  - si el handler termina, devuelve su resultado sin cambios, con éxito o con error;
  - si lanza otra excepción, incluida `DbUpdateException`, la deja pasar.
- **Arquitectura** (`ArchitectureTests`, porque Infrastructure no tiene proyecto de tests):
  - en el modelo de `ApplicationDbContext`, `Wallet`, `Transaction`, `User` y `UserToken` tienen un token de concurrencia sobre la columna `xmin`. No necesita base de datos.
- **Verificación manual**, con la API contra un PostgreSQL desechable:

| Prueba | Resultado esperado | Criterio |
|---|---|---|
| Deshacer el mismo pago con varias peticiones simultáneas | Un solo éxito; las demás, 409 o 400 | 1 |
| Anular la misma transacción con varias peticiones simultáneas | Un solo éxito; las demás, 409 o 400 | 1 |
| Varias transferencias simultáneas entre los mismos wallets, en los dos sentidos | Cada una tiene éxito o responde 409, nunca 500 | 2 y 3 |
| Varios pagos simultáneos desde el mismo wallet | Los rechazados no dejan historial ni cambian su transacción | 2 y 3 |
| Tras cada prueba, comparar el saldo con la suma de `wallet_history` | Coinciden en todos los wallets | 3 |
| Las mismas operaciones, una detrás de otra | Las respuestas de hoy | 5 |
| Swagger | Los 13 endpoints declaran el 409 | — |

  Las pruebas simultáneas se ejecutan también con el código anterior, para confirmar que reproducen el problema.

El criterio 4 lo cubren los tests del comportamiento, que se registra para todos los comandos, y el del modelo.

## 10. Riesgos y preguntas abiertas

- **La web tiene que tratar el 409.** Mientras no lo haga, mostrará su mensaje de error genérico, sin riesgo para los datos. Hay que avisar a la sesión de la web de esta respuesta y de que desaparece el código `User.ConcurrentUpdate`.
- **Interbloqueos:** dos transferencias cruzadas escriben las mismas dos filas. Se espera que EF Core las ordene por clave dentro de un guardado, y entonces no se bloquean entre sí. La prueba de transferencias en los dos sentidos lo comprueba; si apareciera alguno, acabaría en un 500 sin guardar nada.
- **Archivar un wallet mientras se crea un método de pago que lo usa** puede dejar un método activo en un wallet archivado, porque crear el método no escribe la fila del wallet. No mueve dinero: ese método no podría pagar. Se arregla reactivando el wallet.
