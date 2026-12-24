# Reingeniería de wallets (Coinly 2.0) — Diseño

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-9, COI-10, COI-11, COI-12
**Rama:** `feature/wallet-redesign` · **PR:** #15
**Plan:** `docs/features/2026-003-wallet-redesign/wallet-redesign.plan.md`

## 1. Contexto y problema

Un `Wallet` guarda dos saldos, `AvailableAmount` y `SavingsAmount` (`src/Aurora.Coinly.Domain/Wallets/Wallet.cs:16`), y la persona mueve dinero de uno a otro dentro del mismo wallet. El tipo (`Bank`, `Cash`, `EMoney`) no cambia ningún comportamiento.

Problemas que se corrigen, vistos al leer el código:

- **Transferencias sin control:** `TransferBetweenWalletsHandler` llama a `Withdraw` y `Deposit` con un monto suelto, y ninguno comprueba el saldo ni si el wallet está eliminado. Tampoco se comprueba que origen y destino sean distintos ni la fecha.
- **Eliminar con dinero:** `Wallet.Delete` solo mira los métodos de pago activos. El saldo del wallet eliminado desaparece del balance total.
- **Saldo que no se puede cuadrar:** la única forma de corregirlo es registrar un ingreso o un gasto que no existió.
- **Historial poco claro:** una transferencia aparece como un depósito o un retiro cualquiera, con el nombre del otro wallet dentro de un texto fijo.

Historias que cubre, todas del feature `docs/features/2026-003-wallet-redesign/feature.md`:

- `docs/features/2026-003-wallet-redesign/COI-9-daily-and-savings-wallets.story.md`
- `docs/features/2026-003-wallet-redesign/COI-10-wallet-transfers.story.md`
- `docs/features/2026-003-wallet-redesign/COI-11-balance-adjustment.story.md`
- `docs/features/2026-003-wallet-redesign/COI-12-wallet-archiving.story.md`

## 2. Objetivo y criterios de éxito

Cada wallet tiene un único saldo, un tipo con reglas propias y un historial cuyos montos suman siempre ese saldo.

**COI-9 — Definir mis wallets de uso diario y de ahorro**

1. **Dado** que tengo una cuenta con 500 USD para mis gastos, **cuando** creo el wallet de uso diario "Banco" con ese saldo, un icono y un color, **entonces** lo veo en mi lista y en el dashboard con un único saldo de 500 USD. Puedo indicar si permite saldo negativo. Si envío un propósito, o falta el tipo o el icono, recibo un 400.
2. **Dado** que guardo dinero para imprevistos, **cuando** creo el wallet de ahorro "Emergencia" con el propósito "fondo de emergencia", **entonces** lo veo en mi lista como de ahorro y con su propósito. Si falta el propósito, no es uno de la lista o indico que permite saldo negativo, recibo un 400.
3. **Dado** que ya tengo "Banco" y "Emergencia", **cuando** los edito, **entonces** puedo cambiar el nombre, el icono, el color y las notas de ambos, si "Banco" permite saldo negativo y el propósito de "Emergencia". El tipo, la moneda y el saldo no se cambian al editar. Si el wallet que intento ver o editar es de otra persona, recibo un 404, igual que si no existiera.
4. **Dado** que "Emergencia" es de ahorro, **cuando** intento usarlo en un método de pago de contado (al crearlo, editarlo o reactivarlo) o pagar con él un gasto a crédito, **entonces** recibo un 400 y nada cambia. En cambio, si registro en él un ingreso, su saldo sube.
5. **Dado** que no tengo categorías, **cuando** cargo el catálogo sugerido, **entonces** ya no aparece la categoría de gasto "Ahorro e inversión", y "Bienes raíces" está en "Finanzas e impuestos".

**COI-10 — Transferir dinero entre wallets y reconocerlo en el historial**

1. **Dado** que "Banco" tiene 500 USD y "Emergencia" 100 USD, **cuando** transfiero 200 USD de "Banco" a "Emergencia", **entonces** quedan con 300 USD cada uno, y mis ingresos, mis gastos y mis presupuestos no cambian. Funciona igual entre cualquier combinación de wallets de uso diario y de ahorro.
2. **Dado** que "Emergencia" tiene 300 USD, **cuando** intento transferir 400 USD desde él, **entonces** recibo un 400 y ningún saldo cambia. Si el origen es de uso diario y permite saldo negativo, la transferencia se registra y su saldo queda en negativo.
3. **Dado** que quiero transferir, **cuando** el origen y el destino son el mismo wallet, tienen monedas distintas, alguno está eliminado, el monto no es mayor que cero o la fecha es futura, **entonces** recibo un 400 y ningún saldo cambia.
4. **Dado** que en "Banco" hay un saldo inicial, un ingreso, un gasto y una transferencia a "Emergencia", **cuando** consulto su historial entre dos fechas, **entonces** veo cada operación de ese periodo con su tipo, su fecha, su descripción y su monto, positivo si entró y negativo si salió, sin el saldo que quedó. La transferencia dice que el otro wallet es "Emergencia", y en el historial de "Emergencia" dice que es "Banco".
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento transferir desde o hacia uno de ellos, o consultar su historial, **entonces** recibo un 404, igual que si no existiera.

**COI-11 — Ajustar el saldo de un wallet al real**

1. **Dado** que "Efectivo" tiene 100 USD y en mi billetera cuento 85 USD, **cuando** ajusto su saldo a 85 USD, **entonces** queda en 85 USD, y mis ingresos, mis gastos y mis presupuestos no cambian. Funciona igual si el saldo real es mayor, si es cero, y con un wallet de ahorro, por ejemplo una inversión que subió de valor.
2. **Dado** que ajusté "Efectivo" de 100 a 85 USD con la nota "Gastos menores sin registrar", **cuando** consulto su historial, **entonces** veo un ajuste de -15 USD con la fecha de hoy y esa nota. La nota es opcional.
3. **Dado** que "Banco" es de uso diario y permite saldo negativo, **cuando** ajusto su saldo a -50 USD, **entonces** queda en -50 USD. Si no permite saldo negativo, o es un wallet de ahorro, recibo un 400 y nada cambia.
4. **Dado** que "Efectivo" tiene 85 USD, **cuando** intento ajustarlo a 85 USD, o el wallet está eliminado, **entonces** recibo un 400 y su historial no cambia.
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento ajustar uno de ellos, **entonces** recibo un 404, igual que si no existiera.

**COI-12 — Archivar y reactivar wallets sin perder el historial**

1. **Dado** que "Viaje" tiene saldo cero y ningún método de pago de contado activo lo usa, **cuando** lo archivo, **entonces** deja de aparecer en mi lista y en el dashboard, y lo veo en la lista si pido también los archivados. Su historial y las transacciones que lo usan se siguen consultando igual.
2. **Dado** que "Banco" tiene un saldo distinto de cero, a favor o en contra, o lo usa el método de contado activo "Débito", **cuando** intento archivarlo, **entonces** recibo un 400 que dice cuál es el motivo, y sigue activo. Puedo archivarlo después de dejar su saldo en cero y de archivar "Débito" o asignarle otro wallet de uso diario.
3. **Dado** que "Viaje" está archivado, **cuando** intento editarlo, ajustar su saldo, transferir desde o hacia él, registrar en él un ingreso, pagar con él un gasto a crédito, asociarlo a un método de pago o archivarlo otra vez, **entonces** recibo un 400 y nada cambia.
4. **Dado** que "Banco" está archivado, **cuando** lo reactivo, **entonces** vuelve a mi lista con saldo cero y los mismos datos que tenía, y puedo usarlo de nuevo. Los métodos de pago que lo usaban siguen archivados hasta que los reactive. Si el wallet ya estaba activo, recibo un 400.
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento archivar o reactivar uno de ellos, **entonces** recibo un 404, igual que si no existiera.

Donde COI-10 y COI-11 dicen "eliminado", se lee "archivado", como indica COI-12.

## 3. Alcance

**Dentro:**
- Saldo único, tipos de uso diario y de ahorro, propósito e icono.
- Transferencias, ajuste de saldo e historial con monto con signo.
- Archivado y reactivación, en lugar del borrado.
- Reglas nuevas en métodos de pago y pagos: solo wallets de uso diario no archivados.
- Retirada de las cifras de ahorro del dashboard y del resumen mensual.
- Cambio del catálogo inicial de categorías.
- Migración que convierte los datos actuales para que staging siga funcionando.
- Actualización de `README.md`, `CLAUDE.md`, las rules y los ejemplos de las skills que citan lo que desaparece.

**Fuera de alcance:**
- Proteger el saldo ante operaciones simultáneas (`xmin` en `Wallet`): spec propio, recomendado antes de lanzar Coinly 2.0. Ver sección 10.
- Disponible, ahorrado y ahorro del mes en el dashboard, y dejar de sumar USD y EUR en el balance total: feature de rediseño del dashboard.
- Corregir "deshacer pago" y anular gastos de contado: feature de reingeniería de transacciones, antes de lanzar Coinly 2.0.
- Metas con monto y fecha ("Savings goals"), transferencias entre monedas ("Multi-currency") y vencimientos ("Reminders and notifications"): roadmap.
- Anular transferencias o ajustes, y comisiones dentro de una transferencia: no se hará.
- Mover a `Events/` los eventos de `Transactions` y `Budgets`: cuando se toque cada agregado (supuesto 22).

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | El saldo inicial no puede ser negativo. Para empezar en negativo, se crea el wallet y luego se ajusta. | Como hoy. |
| 2 | Se puede quitar el permiso de saldo negativo a un wallet que está en negativo: conserva su saldo, pero no admite más salidas. | Como hoy; ninguna historia lo limita. |
| 3 | La fecha del ajuste la envía la app con el día local de la persona, sin pedírsela, y la API solo acepta hoy o ayer en UTC. | `IDateTimeService.Today` es UTC: en Ecuador, después de las 19:00 el servidor pondría la fecha de mañana. |
| 4 | La descripción en el historial es la de la transacción o la nota del ajuste. Si no hay, es un texto fijo en inglés: `Initial balance`, `Transfer` o `Balance adjustment`. | El otro wallet va en su propio campo, con su nombre actual. La app puede traducir el texto según el tipo. |
| 5 | `LastOperationOn` solo avanza. | Hoy, una operación con fecha pasada la hace retroceder. |
| 6 | Si al archivar fallan el saldo y los métodos activos a la vez, se informa primero del saldo. | Un solo error por respuesta, como en el resto de la API. |
| 7 | Los enums van en inglés: `WalletType` (`Daily`, `Savings`), `SavingsPurpose` (`EmergencyFund`, `OccasionalExpenses`, `SpecificGoal`, `LongTerm`, `General`) y `WalletHistoryType` (`InitialBalance`, `Income`, `Expense`, `Transfer`, `Adjustment`). | Convención del repo. Añadir un propósito no necesita migración. |
| 8 | El tipo es obligatorio al crear (si falta, 400), no cambia después y no se envía al editar. | COI-9.3; igual que en métodos de pago. |
| 9 | `Icon` e `IconErrors` se mueven de `Domain/Categories` a `Domain/Shared`. | Los usan dos agregados. |
| 10 | Se elimina `MonthlySummary.Savings` con su columna. | Nada la alimentaría. El ahorro del mes se podrá calcular desde el historial. |
| 11 | Se eliminan `WalletBalanceUpdatedEvent` y `Wallet.RemoveTransaction`. | El evento no tiene handler y al método solo lo llaman los tests. |
| 12 | `DELETE wallets/{id}` y las dos rutas de asignar desaparecen, y el filtro `deleted` pasa a `archived`. | Archivar reemplaza a eliminar, y transferir a asignar. |
| 13 | Cada consulta tiene su propia respuesta. El historial devuelve solo las operaciones, y `canDelete` pasa a `canArchive`. | Convención de `create-feature` al tocar las consultas de un feature. |
| 14 | Los wallets que aparecen en el dashboard, los métodos de pago y las transacciones muestran también el icono. | El icono dice qué es cada wallet, ahora que el tipo ya no lo dice. |
| 15 | En la transferencia, `transferedOn` se corrige a `transferredOn`. | Errata; el contrato ya cambia. |
| 16 | La API cambia sin versionado. | Como en los dos features anteriores; el front se adapta a la vez. |
| 17 | La migración convierte lo mínimo para que los datos de staging se puedan leer y cuadren. | Los tipos actuales ya no existirían en los enums, y leer esas filas fallaría. |
| 18 | Se acepta el riesgo de dos operaciones simultáneas sobre un mismo wallet. | `.claude/rules/concurrency.md` pide que el tercer agregado protegido cambie el pipeline de comandos, y eso merece su propio spec. |
| 19 | "Deshacer pago" sigue igual, con su error conocido, también si el wallet está archivado. | El feature lo deja para la reingeniería de transacciones. |
| 20 | El balance total del dashboard sigue sumando USD y EUR. | Va en su rediseño. |
| 21 | `README.md`, `CLAUDE.md`, las rules y las skills se actualizan en el mismo PR. | Cambian funciones públicas y ejemplos. |
| 22 | Los eventos de dominio van en `Domain/{Aggregate}/Events/`, un fichero por evento. Se corrigen `CLAUDE.md`, `domain-model.md` y la skill `domain-entity`, que hoy piden un solo `{Entity}DomainEvents.cs`. | Decisión del usuario. `Wallets` se queda sin eventos, así que no crea la carpeta. Los demás se mueven al tocar su agregado, porque cambiar el namespace rompe los mensajes pendientes del outbox. |
| 23 | Un solo spec, una rama y un PR para las cuatro historias. | Comparten la entidad, el historial y la migración. |
| 24 | Un cuerpo que no se puede leer (por ejemplo, un propósito fuera de la lista) devuelve 400 en todos los entornos: se fija `RouteHandlerOptions.ThrowOnBadRequest = false`. | COI-9.2. Por defecto, ASP.NET Core lanza una excepción en Development, y `GlobalExceptionHandler` la convertiría en un 500. En staging y producción ya es un 400. |

## 5. Enfoques considerados

La decisión de fondo es cómo se guarda una transferencia.

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): dos operaciones de historial, una por wallet**, con monto con signo y referencia al otro wallet | Sin tablas nuevas. El saldo es la suma del historial, y el ahorro del mes se puede calcular desde ahí. Las dos operaciones se guardan a la vez. | No hay un registro único de la transferencia: para poder anularlas habría que enlazar las dos. |
| B: una entidad `Transfer` propia, además del historial | Un registro único, con sitio para comisión, anulación o cambio de moneda. | Una tabla y un agregado más para cosas fuera de alcance, y el mismo dato en dos sitios que deben coincidir. |
| C: la transferencia como una transacción de tipo nuevo | Aparece en la lista de transacciones. | Hay que excluirla de ingresos, gastos, presupuestos y dashboard en cada consulta (COI-10.1), y una transacción exige subcategoría. |

Se eligió A porque cumple COI-10 con lo mínimo. Una transferencia equivocada se corrige con otra inversa.

## 6. Diseño

### Domain

**Enums** en `Domain/Wallets/`: `WalletType`, `WalletHistoryType` y `SavingsPurpose`, con los valores del supuesto 7.

**`Icon`** e **`IconErrors`** pasan a `Domain/Shared/` sin cambios.

**`Wallet`** (agregado raíz; pasa a la forma de dos constructores de `domain-entity`):

- Gana `Balance` (`Money`), `Purpose` (`SavingsPurpose?`), `Icon`, `IsArchived` y `ArchivedOnUtc`.
- Pierde `AvailableAmount`, `SavingsAmount`, `TotalAmount`, `IsDeleted`, `DeletedOnUtc`, `AssignToSavings`, `AssignToAvailable`, `Delete`, `RemoveTransaction`, `SetOperations`, y las versiones de `Deposit` y `Withdraw` que no reciben una transacción.

| Método | Comprueba, en este orden |
|---|---|
| `static Result<Wallet> Create(userId, name, Money initialBalance, type, purpose, allowNegative, icon, color, notes, openedOn, createdOnUtc)` | Nombre (`NameRequired`, `NameTooLong`); datos del tipo; saldo inicial no negativo (`NegativeBalanceNotAllowed`) |
| `Update(name, purpose, allowNegative, icon, color, notes, updatedOnUtc)` | No archivado; nombre; datos del tipo |
| `Deposit(transaction, updatedOnUtc)` | Transacción pagada; no archivado; misma moneda |
| `Withdraw(transaction, updatedOnUtc)` | Transacción pagada; no archivado; no es de ahorro (`SavingsCannotPay`); misma moneda; saldo suficiente |
| `TransferTo(Wallet destination, Money amount, DateOnly transferredOn, DateTime updatedOnUtc)` | Monto mayor que cero; wallets distintos; ninguno archivado; misma moneda; saldo suficiente |
| `AdjustBalance(Money balance, string? notes, DateOnly adjustedOn, DateTime updatedOnUtc)` | No archivado; misma moneda; saldo distinto del actual; negativo solo si `AllowNegative` |
| `Archive(archivedOnUtc)` | No archivado; saldo cero (`BalanceNotZero`); sin métodos no archivados (`HasActivePaymentMethods`) |
| `Reactivate(updatedOnUtc)` | Archivado (`IsNotArchived`) |

- **Datos del tipo:**

  | Tipo | `Purpose` | `AllowNegative` |
  |---|---|---|
  | `Daily` | no permitido (`PurposeNotAllowed`) | libre |
  | `Savings` | obligatorio (`PurposeRequired`) | debe ser `false` (`NegativeBalanceNotAllowed`) |

- **Saldo suficiente:** `Balance >= amount`, o `AllowNegative`. Si no, `InsufficientFunds`. Un wallet de ahorro nunca permite saldo negativo, así que tampoco al transferir.
- `TransferTo` cambia los dos wallets y añade una operación a cada uno: `-amount` en el origen y `+amount` en el destino.
- `AdjustBalance` añade una operación con la diferencia, positiva o negativa. Las notas vacías cuentan como ausentes.
- `Archive` necesita `Methods` cargados. `CanBeArchived()` devuelve si pasaría esas comprobaciones; lo usan las respuestas.
- `Reactivate` no cambia el saldo ni los métodos de pago.
- Las comprobaciones de `Deposit` y `Withdraw` están disponibles dentro de Domain sin ejecutar el movimiento, para `Transaction.Pay`.
- `LastOperationOn` pasa a la fecha de la operación solo si es posterior.

**`WalletHistory`** (hija; pasa a la forma con constructor privado parametrizado):
- `Amount` lleva signo. Gana `CounterpartWalletId` (`Guid?`) y `CounterpartWallet` (`Wallet?`), que solo sirve para leer el nombre actual del otro wallet.
- Pierde `AvailableBalance`, `SavingsBalance` e `IsIncrement`.
- `MaxDescriptionLength = 100`, igual que `Transaction.MaxDescriptionLength`.
- **Invariante:** la suma de los montos de un wallet es su `Balance`. Todo cambio de saldo pasa por el mismo punto, que añade la operación.

**`Transaction.Pay`**: tras comprobar que está pendiente, pregunta al wallet si admite el movimiento (`Deposit` para un ingreso, `Withdraw` para un gasto) y luego comprueba la fecha. Solo entonces cambia de estado y mueve el dinero. Deja de repetir las reglas del wallet. `UndoPayment` conserva su comprobación de saldo en los ingresos.

**`PaymentMethod`**: el wallet de un método `Immediate` no puede estar archivado (`WalletErrors.IsArchived`) ni ser de ahorro (`WalletErrors.SavingsCannotPay`). Se aplica en `Create`, `Update` y `Reactivate`.

**`MonthlySummary`**: pierde `Savings`, `UpdateSavings` y el parámetro `savingsAmount` de `Create`.

**Eventos de dominio:** ninguno nuevo. Se eliminan `WalletDomainEvents.cs` y sus dos eventos. `TransactionPaidEvent` sigue actualizando el resumen mensual y el presupuesto; transferencias y ajustes no lanzan eventos, así que no los tocan.

### Application

Handlers y validators `internal sealed`. En los handlers que se tocan, el parámetro pasa de `request` a `command` o `query`.

**`Wallets/`**

| Carpeta | Comando o consulta | Handler |
|---|---|---|
| `Create/` | `CreateWalletCommand(Name, CurrencyCode, Amount, WalletType? Type, SavingsPurpose? Purpose, AllowNegative, Icon, Color, Notes, OpenedOn)` → `Guid` | Construye `Icon` y `Color` y llama a `Create`. |
| `Update/` | `UpdateWalletCommand(Id, Name, SavingsPurpose? Purpose, AllowNegative, Icon, Color, Notes)` | Igual, sobre el wallet cargado. |
| `Transfer/` | `TransferBetweenWalletsCommand(SourceWalletId, DestinationWalletId, Amount, TransferredOn)` | Carga los dos wallets y llama a `TransferTo` con la moneda del origen. Un solo guardado. |
| `AdjustBalance/` | `AdjustWalletBalanceCommand(Id, Balance, AdjustedOn, Notes)` | `AdjustBalance`, con la moneda del wallet. |
| `Archive/` | `ArchiveWalletCommand(Id)` | Carga con `Include(x => x.Methods)`. Sustituye a `Delete/`. |
| `Reactivate/` | `ReactivateWalletCommand(Id)` | `Reactivate`. |
| `GetList/` | `GetWalletListQuery(ShowArchived)` → `WalletSummaryResponse` | Por nombre; sin `ShowArchived` oculta los archivados. Carga `Methods`. |
| `GetById/` | `GetWalletByIdQuery(Id)` → `WalletResponse` | Esté o no archivado. Carga `Methods`. |
| `GetHistory/` | `GetWalletHistoryQuery(Id, DateFrom, DateTo)` → `IReadOnlyCollection<WalletOperationResponse>` | Comprueba que el wallet es de la persona y proyecta las operaciones del rango, por `Date` y `CreatedOnUtc`. |

- Los wallets se cargan con `x.UserId == userContext.UserId`. Sin resultado → `WalletErrors.NotFound`.
- Las consultas usan `AsNoTracking()`.
- **Validators:**
  - `Create`: `Type` presente y dentro del enum; `Purpose` dentro del enum si se indica; nombre con `MustBeValidName(Wallet.MaxNameLength)`; `MustBeValidCurrencyCode`, `MustBeNonNegativeAmount`, `MustBeValidIcon`, `MustBeValidColor`; `Notes` hasta `Wallet.MaxNotesLength`.
  - `Update`: las mismas reglas para los campos que recibe.
  - `Transfer`: ids no vacíos, `MustBePositiveAmount`, y fecha presente y no posterior a `Today`.
  - `AdjustBalance`: saldo con signo que quepa en `numeric(9, 2)`, con una extensión nueva en `MoneyRuleExtensions`; `AdjustedOn` entre `Today` menos un día y `Today`; `Notes` hasta `WalletHistory.MaxDescriptionLength`.
  - `GetHistory`: el actual, `DateTo >= DateFrom`.
  - Las fechas relativas a hoy se evalúan en cada llamada, no al construir el validator.
- **Respuestas** (sustituyen a `WalletModel` y `WalletTransactionModel`):
  - `WalletResponse` y `WalletSummaryResponse`: `WalletId`, `Name`, `CurrencyCode`, `Balance`, `Type`, `Purpose`, `AllowNegative`, `Icon`, `Color`, `CanArchive`, `IsArchived`, `Notes`, `OpenedOn` y `LastOperationOn`.
  - `WalletOperationResponse`: `OperationId`, `Type`, `Description`, `Date`, `Amount` con signo, `TransactionId?` y `CounterpartWallet?` (`WalletOperationCounterpartResponse`, con `WalletId` y `Name`).
- Se eliminan `AssignToSavings/`, `AssignToAvailable/` y `Delete/`.

**`Summary/`**: se elimina `UpdateSavings/`. `AddSummaryTransactionHandler` deja de leer los wallets, y `MonthlySummaryModel` pierde `Savings`.

**`Dashboard/`**: `DashboardSummaryModel` pierde `TotalSavings`, y `MonthlyTrend` pierde `Savings`. `DashboardWalletModel` cambia sus tres montos por `Balance` y gana `Type` e `Icon`. El balance total suma `Balance` de los wallets no archivados.

**`Methods/` y `Transactions/`**: sus handlers no cambian de lógica; las reglas nuevas llegan desde Domain. `PaymentMethodWalletResponse`, `PaymentMethodWalletSummaryResponse` y `TransactionWalletModel` ganan `Icon`.

**`Categories/LoadCatalog/`**: `StarterCategoryCatalog` pierde "Ahorro e inversión", y "Bienes raíces" pasa a "Finanzas e impuestos". Quedan 13 categorías de gasto con 69 subcategorías; las de ingreso no cambian. Las categorías ya cargadas no se tocan.

### Infrastructure

- **`WalletConfiguration`:** `OwnsOne(x => x.Balance)` sobre `balance` y `balance_currency`; `Purpose` con `HasConversion<string>().HasMaxLength(40)`, opcional; `OwnsOne(x => x.Icon)` sobre `icon`; `HasIndex(x => x.UserId)`. Salen `AvailableAmount`, `SavingsAmount` y el `Ignore` de `TotalAmount`.
- **`WalletHistoryConfiguration`:** relación opcional `HasOne(x => x.CounterpartWallet).WithMany()` por `CounterpartWalletId`, con `DeleteBehavior.Restrict`; descripción con `WalletHistory.MaxDescriptionLength`. Salen los dos saldos y el `Ignore` de `IsIncrement`.
- **`MonthlySummaryConfiguration`:** sale `Savings`.

### API

En `Endpoints/Wallets/`:

| Endpoint | Ruta | Éxito | Errores |
|---|---|---|---|
| `CreateWallet` | `POST wallets` | 201 + `Guid` | 400 |
| `UpdateWallet` | `PUT wallets/{id}` | 202 | 400, 404 |
| `TransferBetweenWallets` | `POST wallets/transfer` | 201 | 400, 404 |
| `AdjustWalletBalance` | `PUT wallets/{id}/balance` con `{ balance, adjustedOn, notes }` | 202 | 400, 404 |
| `ArchiveWallet` | `PUT wallets/{id}/archive` | 202 | 400, 404 |
| `ReactivateWallet` | `PUT wallets/{id}/reactivate` | 202 | 400, 404 |
| `GetWallets` | `GET wallets?archived=` | 200 | — |
| `GetWalletById` | `GET wallets/{id}` | 200 | 404 |
| `GetWalletHistory` | `GET wallets/{id}/history?dateFrom=&dateTo=` | 200 | 400, 404 |

- Se eliminan `DeleteWallet`, `AssignToSavingsWallet` y `AssignToAvailableWallet`.
- Todos declaran además el 500, como el resto de endpoints.
- `Aurora.Coinly.Api.http` gana las rutas de wallets.
- `Program.cs` o su extensión de servicios fija `ThrowOnBadRequest = false` (supuesto 24). Afecta a todos los endpoints, solo en Development.

### Cómo se cumple cada criterio

| Criterio | Dónde |
|---|---|
| COI-9.1 | `Wallet.Create` con `Daily`: un solo `Balance`, `PurposeNotAllowed`. Tipo e icono obligatorios en el validator. Lista y dashboard con `Balance`. |
| COI-9.2 | `Wallet.Create` con `Savings`: `PurposeRequired`, `NegativeBalanceNotAllowed`. Un propósito fuera de la lista → 400 al leer la petición (supuesto 24) o en el validator. |
| COI-9.3 | `Wallet.Update`, con las mismas reglas y sin recibir tipo, moneda ni saldo. Filtro por `UserId` → 404. |
| COI-9.4 | `PaymentMethod` y `Withdraw` → `SavingsCannotPay`; `Deposit` no mira el tipo. |
| COI-9.5 | `StarterCategoryCatalog`. |
| COI-10.1 | `Wallet.TransferTo`, que no crea transacciones ni eventos. |
| COI-10.2 | `TransferTo` → `InsufficientFunds`, salvo `AllowNegative`. |
| COI-10.3 | `TransferTo` → `SameWalletTransfer`, `CurrenciesNotMatch`, `IsArchived`; monto y fecha en el validator. |
| COI-10.4 | `GetWalletHistoryQuery`, con monto con signo y `CounterpartWallet`. |
| COI-10.5 | Filtro por `UserId` al cargar cada wallet y al consultar el historial → 404. |
| COI-11.1 | `Wallet.AdjustBalance`, que no crea transacciones ni eventos. |
| COI-11.2 | Operación `Adjustment` con la diferencia, `AdjustedOn` y la nota. |
| COI-11.3 | `AdjustBalance` → `NegativeBalanceNotAllowed`, salvo `AllowNegative`. |
| COI-11.4 | `AdjustBalance` → `BalanceUnchanged` o `IsArchived`. |
| COI-11.5 | Filtro por `UserId` → 404. |
| COI-12.1 | `Archive`; `GetWalletListQuery(ShowArchived)`; el dashboard filtra los archivados; detalle, historial y transacciones no miran si lo está. |
| COI-12.2 | `Archive` → `BalanceNotZero` o `HasActivePaymentMethods`. |
| COI-12.3 | `Update`, `AdjustBalance`, `TransferTo`, `Deposit`, `Withdraw`, `Archive` y `PaymentMethod` → `Wallet.IsArchived`. |
| COI-12.4 | `Reactivate`, que solo quita el archivado; `IsNotArchived` si ya estaba activo. |
| COI-12.5 | Filtro por `UserId` → 404. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| El wallet no existe o es de otro usuario | `Wallet.NotFound` | 404 |
| Nombre vacío o demasiado largo | `Wallet.NameRequired`, `Wallet.NameTooLong` | 400 |
| Ahorro sin propósito | `Wallet.PurposeRequired` | 400 |
| Uso diario con propósito | `Wallet.PurposeNotAllowed` | 400 |
| Saldo inicial negativo, ahorro que permite saldo negativo, o ajuste negativo donde no se permite | `Wallet.NegativeBalanceNotAllowed` | 400 |
| Pagar con un wallet de ahorro, o asociarlo a un método de contado | `Wallet.SavingsCannotPay` | 400 |
| Transferir al mismo wallet | `Wallet.SameWalletTransfer` | 400 |
| Transferir un monto que no es mayor que cero | `Wallet.InvalidTransferAmount` (antes lo detiene el validator) | 400 |
| Monedas distintas al pagar o transferir | `Wallet.CurrenciesNotMatch` | 400 |
| Pagar o transferir sin saldo suficiente | `Wallet.InsufficientFunds` | 400 |
| Ajuste que no cambia el saldo | `Wallet.BalanceUnchanged` | 400 |
| Archivar con saldo distinto de cero | `Wallet.BalanceNotZero` | 400 |
| Archivar con métodos de contado activos | `Wallet.HasActivePaymentMethods` | 400 |
| Usar, editar o volver a archivar un wallet archivado | `Wallet.IsArchived` | 400 |
| Reactivar un wallet activo | `Wallet.IsNotArchived` | 400 |
| Entrada inválida (tipo ausente, fecha futura, nota larga) | `ValidationError` | 400 |

Se eliminan `Wallet.IsDeleted`, `Wallet.UnableToAssignToAvailable`, `Wallet.UnableToAssignToSavings` y `Wallet.TransactionNotBelongs`.

## 8. Datos y migraciones

Una migración, `RedesignWallets`, generada con `dotnet ef` y completada a mano con `migrationBuilder.Sql` y `RenameColumn`.

**`Up`**, en este orden dentro de cada tabla:

1. **`wallets`:**
   - suma `savings_amount` a `available_amount` y borra las dos columnas de ahorro;
   - renombra `available_amount` → `balance` y `available_amount_currency` → `balance_currency`;
   - renombra `is_deleted` → `is_archived` y `deleted_on_utc` → `archived_on_utc`;
   - pone `type = 'Daily'` en todas las filas;
   - añade `purpose`, opcional, e `icon`, `NOT NULL` con valor inicial `'wallet'`;
   - crea el índice de `user_id`.
2. **`wallet_history`:**
   - borra las filas `AssignedToSavings` y `AssignedToAvailable`, que no cambian el total;
   - pone en negativo el monto de las filas `Withdrawal`;
   - traduce los tipos: `Created` → `InitialBalance`; con `transaction_id`, `Deposit` → `Income` y `Withdrawal` → `Expense`; sin él, ambos → `Transfer`;
   - borra las cuatro columnas de saldos;
   - añade `counterpart_wallet_id`, opcional, con su clave foránea e índice.
3. **`monthly_summaries`:** borra `savings`.
4. **`outbox_messages`:** borra los mensajes **pendientes** de `WalletSavingsUpdatedEvent` y `WalletBalanceUpdatedEvent`, cuyo tipo ya no existe.

Si EF genera borrar y crear en lugar de renombrar, se cambia a mano: si no, se perderían los saldos y los wallets eliminados volverían a aparecer activos.

**Comprobación tras `Up`:** en cada wallet, la suma de `wallet_history.amount` es igual a `balance`.

**`Down`:** vuelve al esquema anterior con valores que la versión anterior puede leer: el saldo entero como disponible, el ahorro en cero, tipo `Bank`, tipos de historial equivalentes con montos positivos y los saldos de cada operación en cero. No recupera el reparto entre disponible y ahorro, los tipos originales, el ahorro mensual ni las filas borradas.

- **Datos anteriores:** las transferencias antiguas no dicen cuál era el otro wallet, solo su texto. Un wallet eliminado que tenía dinero queda archivado con ese saldo y, si se reactiva, vuelve con él.
- Staging aplica la migración al arrancar; producción, a mano.

**Documentación que cambia en el mismo PR:**
- `README.md`: wallets, dashboard, y los tipos en la tabla de proyectos.
- `CLAUDE.md`: ubicación de `Icon`, ejemplo de evento y convención de `Events/`.
- Rules: `domain-model.md` (saldo único, tipos, archivado, `Icon`, eventos), `domain-events-outbox.md`, `ef-core-queries.md`, `startup-and-migrations.md` (la migración nueva), y `documentation.md`, `unit-tests.md` y `architecture-tests.md` si citan algo eliminado.
- Skills `domain-entity`, `create-feature` y `unit-testing`, y el agente `code-reviewer`: ejemplos de `AssignToSavings`, `AvailableAmount`, `WalletSavingsUpdatedEvent` y `IsDeleted` en wallets.

## 9. Tests

- **Domain:**
  - `WalletTests`:
    - crear y editar cada tipo (COI-9.1 a COI-9.3);
    - ingreso en un wallet de ahorro y gasto rechazado (COI-9.4);
    - transferir entre tipos, sin saldo, en negativo, al mismo wallet, con otra moneda y con uno archivado (COI-10.1 a COI-10.3);
    - ajustar hacia arriba, hacia abajo, a cero, en negativo y sin cambio, con y sin nota (COI-11.1 a COI-11.4);
    - archivar y reactivar, con saldo a favor, en contra, y con métodos activos y archivados (COI-12.2 a COI-12.4);
    - la suma del historial es el saldo después de cada operación, y `LastOperationOn` no retrocede.
  - `TransactionTests`: pagar un gasto desde un wallet de ahorro o archivado falla y sigue pendiente (COI-9.4, COI-12.3); un ingreso en uno archivado falla (COI-12.3).
  - `PaymentMethodTests`: wallet de ahorro o archivado al crear, editar y reactivar (COI-9.4, COI-12.3).
  - `IconTests` pasa a `Shared/`. Builder `WalletData` actualizado, con fechas fijas.
- **Application:**
  - `CreateWalletHandler`, `UpdateWalletHandler`, `TransferBetweenWalletsHandler`, `AdjustWalletBalanceHandler`, `ArchiveWalletHandler` y `ReactivateWalletHandler`: caso correcto, wallet ajeno → `NotFound`, y sin guardar cuando el dominio falla (COI-9.3, COI-10.5, COI-11.5, COI-12.5).
  - `CreateWalletValidator`, `TransferBetweenWalletsValidator` y `AdjustWalletBalanceValidator`: tipo ausente, fecha futura, y ajuste de hoy, ayer, anteayer y mañana.
  - `GetWalletListHandler`: oculta los archivados salvo que se pidan (COI-12.1). `GetWalletByIdHandler` y `GetWalletHistoryHandler`: wallet ajeno → `NotFound`; el historial muestra montos con signo y el otro wallet (COI-10.4).
  - `GetDashboardSummaryHandler`: un saldo por wallet y sin archivados (COI-9.1, COI-12.1).
  - `StarterCategoryCatalogTests`: 13 y 69, y "Bienes raíces" en "Finanzas e impuestos" (COI-9.5).
- **Arquitectura:** sin cambios en los tests. Cubren los comandos, handlers, validators, endpoints y errores nuevos.
- **Verificación manual** (en `docker compose`):
  - Aplicar la migración sobre una base con wallets con ahorro, uno eliminado, transferencias y asignaciones. Comprobar que el historial suma el saldo y que todo se puede leer desde la API. Probar `Down` y volver a aplicar `Up`.
  - Crear un wallet de ahorro con un propósito que no existe → 400, no 500 (COI-9.2).
  - Archivar un wallet con un método de contado activo → 400 (COI-12.2). Los tests con dobles no detectan que falte cargar los métodos.
  - Transferir, renombrar el destino y ver su nombre nuevo en el historial (COI-10.4).
  - Transferir y ajustar, y comprobar unos segundos después que el resumen mensual y los presupuestos no cambian (COI-10.1, COI-11.1).
  - Archivar un wallet con transacciones: su historial y sus transacciones se siguen viendo (COI-12.1).

## 10. Riesgos y preguntas abiertas

- **Migración ajustada a mano:** los tests no cubren las conversiones ni los renombres. Hay que probarla antes de fusionar en `staging`, donde un fallo tumbaría el despliegue.
- **Contrato de la API:** cambian rutas y campos de wallets y del dashboard, y las respuestas de métodos de pago y transacciones ganan campos, todo sin versionado. El front tiene que adaptarse a la vez.
- **Concurrencia en `Wallet`:** dos operaciones simultáneas sobre un wallet pueden perder una actualización, y entonces el saldo deja de coincidir con su historial. Se acepta por ahora (supuesto 18). Un ajuste corrige el saldo, pero no esa diferencia con el historial. Conviene protegerlo antes de lanzar Coinly 2.0.
- **"Deshacer pago":** sigue sin devolver el dinero al wallet, así que el saldo puede no coincidir con el real hasta la reingeniería de transacciones.
- **Preguntas abiertas:** ninguna.
