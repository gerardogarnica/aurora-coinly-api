# Reingeniería del dashboard (Coinly 2.0) — Diseño

**Fecha:** 2026-12-29
**Estado:** Implementado
**Tickets:** COI-25, COI-26, COI-27
**Rama:** `feature/dashboard-redesign` · **PR:** #18
**Plan:** `docs/features/2026-006-dashboard-redesign/dashboard-redesign.plan.md`

## 1. Contexto y problema

`GET /dashboard` no dice cuánto se puede gastar, y sus cifras no son de fiar (`src/Aurora.Coinly.Application/Dashboard/GetSummary/GetDashboardSummaryHandler.cs`):

- El balance suma monedas distintas, mezcla lo disponible con lo ahorrado y no resta la deuda a crédito (`:84`). El gasto por categoría también suma monedas distintas (`:164`), y las tarjetas y la tendencia solo cuentan USD (`:8`).
- El gasto del mes sale de dos sitios con dos fechas: el desglose cuenta al comprar, y las tarjetas y la tendencia leen `MonthlySummary`, que cuenta al pagar (`src/Aurora.Coinly.Application/Summary/RecalculateMonth/RecalculateMonthlySummaryHandler.cs:92`).
- Desde la décima categoría, el resto se suma en "Others" (`:214`).
- Los próximos pagos son cinco transacciones sueltas, sin agrupar por tarjeta ni incluir lo planificado (`:255`).
- El mes es el de UTC, no el de la persona (`:19`).

El inicio nuevo de la web no lo usa: hace cuatro llamadas y calcula las cifras en el cliente. No cuenta las deudas de hace más de 365 días, porque la lista de transacciones exige un periodo.

`MonthlySummary` solo alimenta las tarjetas y la tendencia, que ninguna pantalla nueva muestra. La consulta por año (`src/Aurora.Coinly.Application/Summary/GetListByYear/`) no tiene endpoint.

Historias:
- `docs/features/2026-006-dashboard-redesign/COI-25-money-left.story.md`
- `docs/features/2026-006-dashboard-redesign/COI-26-month-spending.story.md`
- `docs/features/2026-006-dashboard-redesign/COI-27-upcoming.story.md`

## 2. Objetivo y criterios de éxito

Una sola llamada devuelve, por moneda, lo que queda y el gasto del mes, junto con lo que viene en 60 días. Ninguna de esas cifras se guarda: salen de los wallets y las transacciones en cada consulta.

**COI-25, ver cuánto me queda de verdad en cada moneda:**

1. **Dado** que tengo 800 USD en "Banco" y 50 en "Efectivo", de uso diario, 1000 en "Emergencias", de ahorro, y gastos pendientes de 300 USD con "Visa", 120 con "Diners" y 80 con "American", **cuando** consulto el dashboard, **entonces** veo que tengo 850 USD, debo 500 y me quedan 350. También veo cuánto debo con cada tarjeta, de mayor a menor. Los 1000 ahorrados aparecen aparte.
2. **Dado** que debo a crédito más de lo que tengo, **cuando** consulto el dashboard, **entonces** lo que me queda es negativo e indica cuánto me falta. Cuenta toda la deuda pendiente: la vencida, la que vence dentro de meses, la de compras de hace más de un año y la de un método archivado.
3. **Dado** el caso del criterio 1, **cuando** pago los 300 USD de "Visa" desde "Banco", **entonces** tengo 550, debo 200 y me siguen quedando 350. **Cuando** anulo un gasto pendiente, deja de contar en lo que debo. **Cuando** planifico un gasto o un ingreso, no cambia ninguna de estas cifras.
4. **Dado** que tengo 850 USD y una deuda de 40 EUR, sin ningún wallet en euros, **cuando** consulto el dashboard, **entonces** veo cada moneda por separado, sin convertirlas ni sumarlas: en euros tengo 0 y me faltan 40. Una moneda en la que solo tengo ahorros también aparece.
5. **Dado** que tengo wallets de los dos tipos y uno archivado, **cuando** consulto el dashboard, **entonces** veo los activos con su nombre, icono, color, saldo y tipo, y el propósito en los de ahorro. El archivado no aparece. Si aún no tengo wallets ni deudas, recibo una respuesta sin monedas ni wallets, y no un error.

**COI-26, ver en qué se fue mi dinero este mes:**

1. **Dado** que este mes gasté 200 USD en "Alimentación" con "Efectivo", 100 en "Alimentación" con "Visa", que sigue pendiente, y 60 en "Transporte", **cuando** consulto el dashboard, **entonces** veo 360 USD gastados: 300 en "Alimentación" y 60 en "Transporte", cada una con su icono y su color, de mayor a menor. Un gasto planificado, uno anulado o un ingreso no cuentan.
2. **Dado** que en marzo compré algo de 90 USD con "Visa", **cuando** lo pago en abril, **entonces** no aparece en el gasto de abril, porque contó en marzo. Pagar un gasto de este mes o deshacer su pago tampoco cambia la cifra.
3. **Dado** que este mes gasté en 14 categorías, **cuando** consulto el dashboard, **entonces** veo las 14, sin ninguna agrupación "Others". Si archivé una después de gastar en ella, sigue apareciendo. Si moví una subcategoría a otra categoría, sus gastos cuentan en la nueva.
4. **Dado** que este mes gasté 360 USD y 25 EUR, **cuando** consulto el dashboard, **entonces** veo el total y las categorías de cada moneda por separado, sin sumarlas. Una categoría con gastos en las dos aparece en ambas. Si este mes no he gastado nada, veo cero y ninguna categoría.
5. **Dado** que en mi ciudad es 31 de marzo a las 20:00 y en UTC ya es 1 de abril, **cuando** consulto el dashboard indicando mi fecha, **entonces** veo el gasto de marzo. Si no la indico, se usa la fecha UTC; si se aleja más de un día de ella, recibo un 400.

**COI-27, ver lo que viene:**

1. **Dado** que hoy es 10 de marzo, tengo tres compras de 100 USD con "Visa" que vencen el 25 y planifiqué mi sueldo de 1000 USD para el 30, **cuando** consulto el dashboard, **entonces** veo primero un solo pago de "Visa" de 300 USD para el 25 y después el sueldo. De lo planificado veo la descripción, la fecha, el monto, si es ingreso o gasto, y el icono y el color de su categoría.
2. **Dado** que además tengo una compra de 90 USD con "Visa" que venció el 5 de marzo y un gasto planificado para el 8 que no he confirmado, **cuando** consulto el dashboard, **entonces** aparecen al principio, señalados como atrasados. El pago vencido va separado del que vence el 25, y aparece por antiguo que sea.
3. **Dado** que hoy es 10 de marzo, **cuando** consulto el dashboard, **entonces** veo todo lo que tiene fecha hasta el 9 de mayo, 60 días adelante, y nada posterior. Si no hay nada, veo una lista vacía. "Hoy" es la fecha que indico, con las mismas reglas que en COI-26, criterio 5.
4. **Dado** que tengo compras de 300 USD y 40 EUR con "Visa" que vencen el mismo día, **cuando** consulto el dashboard, **entonces** veo un solo pago con sus dos montos, sin sumarlos. Los pagos de "Visa" y "Diners" van separados, aunque venzan el mismo día.
5. **Dado** el caso del criterio 1, **cuando** pago una de las tres compras de "Visa", **entonces** su pago baja a 200 USD, y desaparece cuando las pago todas. **Cuando** confirmo el sueldo o descarto un gasto planificado, deja de aparecer. Si confirmo un gasto con una tarjeta, pasa a sumar en el pago de esa tarjeta.

## 3. Alcance

**Dentro:**
- Contrato nuevo de `GET /dashboard`, con la fecha de la persona.
- Retirada del resumen mensual completo: agregado, tabla, consulta por año, recálculo y los eventos de pago que lo disparaban.
- Retirada de `ICoinlyDbContextFactory`, que se queda sin uso.
- `README.md`, `CLAUDE.md`, y las rules y skills que describen o ponen de ejemplo lo que se retira.

**Fuera de alcance:**
- Evolución mes a mes y gráficos: feature de informes, todavía sin carpeta.
- Adaptar la web: se hace en su repositorio, cuando esto esté en `staging`.
- Elegir una moneda principal y convertir monedas: después, y "Multi-currency" en el roadmap.
- Avisos de pagos: "Reminders and notifications" en el roadmap.
- Reintentos y deuda técnica del outbox: `docs/reviews/short-term-remediation.md`, puntos 2, 3 y 11.
- Migrar los resúmenes actuales: no se hará.

## 4. Supuestos y decisiones

| # | Supuesto o decisión | Motivo |
|---|---|---|
| 1 | Una moneda aparece si tiene un wallet activo, deuda pendiente o gasto este mes. Se ordenan por código. | COI-25.4 y COI-26.4. Es el orden del plan del mes. |
| 2 | Los wallets se ordenan por nombre. | Como hoy. La web deduce la moneda principal del primero de uso diario. |
| 3 | Está atrasado lo que tiene fecha anterior a hoy. Lo que vence hoy no lo está. | COI-27.2. Es la regla de las transacciones. |
| 4 | Con la misma fecha, van primero los pagos de crédito y después lo planificado. Dentro de cada grupo, por nombre o descripción, y por id si coinciden. | Un orden estable entre consultas. |
| 5 | Lo planificado muestra su categoría, pero no el método ni el wallet previstos. | La pantalla no los usa. |
| 6 | Lo que queda es una sola cifra, negativa si falta dinero. | COI-25.2. Igual que lo libre en el plan. |
| 7 | Misma ruta, con `today` opcional y un contrato nuevo sin versionar. | Decisión del usuario. La web nueva todavía no llama a esta ruta; solo afecta a la anterior si sigue desplegada. |
| 8 | `today` admite un día de margen respecto a UTC. Sin él se usa la fecha UTC. La validación, repetida hoy en dos consultas de transacciones, pasa a una regla común que usan las tres. | COI-26.5. Un tercer duplicado podría divergir. |
| 9 | El gasto del mes parte de `GetPurchases`, la consulta que ya usan presupuestos y plan. | Los tres cuentan las mismas compras. |
| 10 | La deuda y los pagos que vienen salen de una sola consulta de pendientes. | No pueden contradecirse. |
| 11 | Las consultas van en secuencia, con `ICoinlyDbContext`. `ICoinlyDbContextFactory` se elimina. | El dashboard era su único uso (sección 5). |
| 12 | El outbox se conserva, sin nadie que atienda eventos por ahora. Se eliminan `TransactionPaidEvent` y `TransactionUnpaidEvent`. | Los eventos de usuario siguen escribiendo en él, y los recordatorios del roadmap lo necesitarían. Resuelve la pregunta abierta del feature. |
| 13 | Los dos tests de arquitectura sobre manejadores de eventos aceptan que no haya ninguno. | Exigen al menos uno, y no quedará ninguno. |
| 14 | La migración elimina la tabla `monthly_summaries` y el índice por usuario y fecha de pago. | Ese índice solo servía al resumen. |
| 15 | No se añaden índices. | Ya hay uno por usuario y fecha de transacción, y los pendientes y planificados de una persona son pocos. |
| 16 | Los 60 días son fijos, sin parámetro ni configuración. | COI-27, fuera de alcance. |
| 17 | Los reintentos y la deuda técnica del outbox no se tocan. | Tienen su propio punto en la remediación. |

## 5. Enfoques considerados

| Enfoque | Ventajas | Inconvenientes |
|---|---|---|
| **A (elegido): una llamada, consultas en secuencia** | La web pide todo de una vez. Es el código más simple y sigue el patrón de `GetMonthlyPlanHandler`. Se elimina la factoría de contextos. | El tiempo es la suma de cinco consultas pequeñas. |
| B: una llamada, consultas en paralelo | Tarda lo que la consulta más lenta. Es lo que hace hoy. | Cada petición abre hasta cinco conexiones, y hay que conservar la factoría solo para esto. |
| C: una llamada por bloque | Cada bloque se carga y falla por separado, y se puede reutilizar. | La web tiene que esperarlas todas, porque no muestra cifras a medias. Un pago hecho entre dos llamadas deja cifras que no cuadran. |

Se eligió A porque el inicio espera a tenerlo todo antes de mostrar nada, y las consultas son de una sola persona. Si se vuelve lento, `PerformanceBehavior` avisa de lo que pasa de 500 ms, y se puede pasar a B sin cambiar la respuesta.

## 6. Diseño

### Domain

- Se elimina `Summary/`, con `MonthlySummary`.
- Se eliminan `TransactionPaidEvent` y `TransactionUnpaidEvent`. `Transaction` deja de lanzarlos al pagar, anular y deshacer un pago, y no cambia nada más.
- No hay entidades, reglas ni errores nuevos.

### Application

**`Dashboard/Get/`** (nuevo), con `GetDashboardQuery(DateOnly? Today)`, `GetDashboardHandler`, `GetDashboardValidator` y `DashboardResponse.cs`.

El handler recibe `ICoinlyDbContext`, `IUserContext` e `IDateTimeService`. Hace cinco consultas en secuencia, todas con `AsNoTracking` y filtradas por `UserId`:

| # | Consulta | De ella sale |
|---|---|---|
| 1 | Wallets no archivados, por nombre | Lo que hay, lo ahorrado y la lista de wallets |
| 2 | Transacciones `Pending`, sumadas en SQL por método, vencimiento y moneda, sin límite de fecha | La deuda por método, y los pagos con vencimiento hasta hoy más 60 días |
| 3 | Transacciones `Planned` con fecha hasta hoy más 60 días, proyectadas, incluidas las de fecha pasada | Lo planificado que viene |
| 4 | `GetPurchases` del mes de hoy, sumadas en SQL por categoría actual y moneda | El gasto del mes |
| 5 | Las categorías de la consulta 4, archivadas o no | Su nombre, icono y color |

Reglas de cálculo, por moneda:
- **Lo que hay:** suma de los wallets `Daily`. Uno en negativo resta.
- **Lo ahorrado:** suma de los wallets `Savings`.
- **Lo que se debe:** suma de los pendientes. Solo un gasto a crédito puede estar pendiente. El desglose por método va de mayor a menor, y por nombre si coinciden, aunque el método esté archivado.
- **Lo que queda:** lo que hay menos lo que se debe.
- **Lo gastado:** la suma de sus categorías, que van de mayor a menor y por nombre si coinciden.

Lo que viene:
- Un pago por cada par de método y vencimiento, con un monto por moneda, ordenados por código.
- Un elemento por cada transacción planificada, aunque lleve método.
- Se ordena por fecha, así que lo atrasado queda primero, y después según el supuesto 4.

**`DashboardResponse`** y sus registros anidados:

| Registro | Campos |
|---|---|
| `DashboardResponse` | `Today`, `Currencies`, `Upcoming`, `Wallets` |
| `DashboardCurrencyResponse` | `Currency`, `Balance`, `Owed`, `Remaining`, `Saved`, `Debts`, `Spent`, `Categories` |
| `DashboardDebtResponse` | `PaymentMethodId`, `Name`, `Amount` |
| `DashboardCategorySpendingResponse` | `CategoryId`, `Name`, `Icon`, `Color`, `Amount` |
| `DashboardUpcomingResponse` | `Kind`, `Date`, `IsOverdue`, `Amounts`, `PaymentMethod?`, `Planned?` |
| `DashboardAmountResponse` | `Currency`, `Amount` |
| `DashboardPaymentMethodResponse` | `PaymentMethodId`, `Name` |
| `DashboardPlannedResponse` | `TransactionId`, `Description`, `Type`, `Category` |
| `DashboardPlannedCategoryResponse` | `CategoryId`, `Name`, `Icon`, `Color` |
| `DashboardWalletResponse` | `WalletId`, `Name`, `CurrencyCode`, `Balance`, `Type`, `Purpose?`, `Icon`, `Color` |

- `Kind` es el enum `DashboardUpcomingKind` (`CreditPayment`, `Planned`) y dice cuál de los dos objetos viene relleno. El otro es `null`.
- `Balance` de una moneda es solo lo de uso diario.
- Los enums viajan como texto.

Ejemplo, recortado:

```json
{
  "today": "2027-03-10",
  "currencies": [{
    "currency": "USD",
    "balance": 850, "owed": 500, "remaining": 350, "saved": 1000,
    "debts": [{ "paymentMethodId": "…", "name": "Visa", "amount": 300 }],
    "spent": 360,
    "categories": [{ "categoryId": "…", "name": "Alimentación", "icon": "…", "color": "…", "amount": 300 }]
  }],
  "upcoming": [
    { "kind": "CreditPayment", "date": "2027-03-25", "isOverdue": false,
      "amounts": [{ "currency": "USD", "amount": 300 }],
      "paymentMethod": { "paymentMethodId": "…", "name": "Visa" }, "planned": null },
    { "kind": "Planned", "date": "2027-03-30", "isOverdue": false,
      "amounts": [{ "currency": "USD", "amount": 1000 }], "paymentMethod": null,
      "planned": { "transactionId": "…", "description": "Sueldo", "type": "Income",
        "category": { "categoryId": "…", "name": "Salario", "icon": "…", "color": "…" } } }
  ],
  "wallets": [{ "walletId": "…", "name": "Banco", "currencyCode": "USD", "balance": 800,
    "type": "Daily", "purpose": null, "icon": "…", "color": "…" }]
}
```

**`Abstractions/Validations/`**: regla `MustBeLocalToday(dateTimeService)` para un `DateOnly?`: vacía, o entre ayer y mañana en UTC. La usan `GetDashboardValidator`, `GetTransactionListValidator` y `GetTransactionByIdValidator`, sin cambiar lo que aceptan los dos últimos.

**Se elimina:**
- `Dashboard/GetSummary/` y `DashboardSummaryModel.cs`;
- `Summary/`, con la consulta por año y el recálculo;
- `UpdateSummaryOnTransactionPaidEventHandler` y `UpdateSummaryOnTransactionUnpaidEventHandler`;
- `ICoinlyDbContextFactory` y `ICoinlyDbContext.MonthlySummaries`.

`IDomainEventHandler<>` y su registro por escaneo se conservan.

### Infrastructure

- Se eliminan `MonthlySummaryConfiguration`, el `DbSet` de resúmenes, y `CoinlyDbContextFactory` con su registro. `AddDbContextFactory<ApplicationDbContext>` se conserva, porque crea el contexto de cada petición.
- `TransactionConfiguration` pierde el índice `{ UserId, PaymentDate }`.
- El outbox, su job y el despachador no cambian. El despachador ya admite eventos sin manejador, como los de usuario.

### API

- `Endpoints/Dashboard/GetDashboard.cs`: `GET /dashboard?today=2027-03-10`, con `today` opcional. Declara 200, 400 y 500.

### Cómo se cumple cada criterio

| Criterio | Respuesta |
|---|---|
| COI-25.1 | Consultas 1 y 2; `Balance`, `Owed`, `Remaining`, `Saved` y `Debts`. |
| COI-25.2 | `Remaining` negativo. La consulta 2 no limita la fecha ni mira si el método está archivado. |
| COI-25.3 | Pagar baja el wallet y saca la transacción de los pendientes. Anulados y planificados no son `Pending`. |
| COI-25.4 | Supuesto 1; nunca se suman montos de monedas distintas. |
| COI-25.5 | Consulta 1 y `DashboardWalletResponse`. Sin datos, las tres listas van vacías, con un 200. |
| COI-26.1 | Consultas 4 y 5. `GetPurchases` solo incluye gastos pagados y pendientes. |
| COI-26.2 | `GetPurchases` filtra por fecha de compra. |
| COI-26.3 | Sin tope de categorías. Se agrupa por la categoría actual, y la consulta 5 no excluye las archivadas. |
| COI-26.4 | Se agrupa también por moneda. Una moneda sin gasto lleva `Spent` en cero y `Categories` vacía. |
| COI-26.5 | `today` y `MustBeLocalToday`. |
| COI-27.1 | Consultas 2 y 3, mezcladas por fecha. |
| COI-27.2 | `IsOverdue`, sin límite hacia atrás. |
| COI-27.3 | Hasta hoy más 60 días, incluido ese día. |
| COI-27.4 | Un pago por método y vencimiento, con `Amounts` por moneda. |
| COI-27.5 | Se calcula en cada consulta: lo pagado, confirmado o descartado deja de cumplir los filtros. |

## 7. Errores y códigos HTTP

| Caso | Error | HTTP |
|---|---|---|
| `today` se aleja más de un día de la fecha UTC | `ValidationError` | 400 |
| `today` no es una fecha | Error de lectura del parámetro | 400 |
| Sin sesión | — | 401 |
| Sin wallets, deudas, gastos ni nada por venir | — | 200, con listas vacías |

No hay 404: no se pide ningún recurso por id, y los datos de otra persona no aparecen.

## 8. Datos y migraciones

Una migración, `RemoveMonthlySummary`:
- elimina la tabla `coinly.monthly_summaries`;
- elimina el índice `ix_transactions_user_id_payment_date`.

- **Datos existentes:** se pierden los resúmenes guardados, y no hace falta conservarlos porque se pueden obtener de las transacciones.
- **Reversible:** `Down` recrea la tabla, vacía, y el índice.
- **Outbox:** un evento de pago sin procesar al desplegar fallará una vez, porque su clase ya no existe, y quedará con el error registrado. No afecta a ninguna cifra. Se evita dejando vaciar el outbox antes de desplegar.
- **Entornos:** Staging migra al arrancar. En Producción hay que aplicarla a mano, después de desplegar: la versión anterior todavía usa la tabla, y la nueva funciona con ella o sin ella.

## 9. Tests

- **Domain:** se elimina `MonthlySummaryTests`. En `TransactionTests` se eliminan las comprobaciones de los dos eventos, y se conservan las del estado, el saldo y el historial.
- **Application:**
  - `GetDashboardHandlerTests` sustituye a `GetDashboardSummaryHandlerTests`, con las cifras de los ejemplos:
    - lo que queda: varias tarjetas en orden, deuda mayor que el saldo, deuda vencida, lejana, antigua y de un método archivado, wallet en negativo (COI-25.1, COI-25.2);
    - pagar, anular y planificar (COI-25.3);
    - monedas con solo deuda, solo ahorro o solo gasto (COI-25.4, COI-26.4);
    - wallets activos con propósito, y usuario sin datos (COI-25.5);
    - gasto por fecha de compra, pagado en otro mes, sin planificados, anulados ni ingresos (COI-26.1, COI-26.2);
    - catorce categorías, categoría archivada y subcategoría movida (COI-26.3);
    - el mes de la fecha indicada, y la fecha UTC si falta (COI-26.5);
    - pagos agrupados por método y vencimiento, en una y dos monedas (COI-27.1, COI-27.4);
    - atrasados primero, lo que vence hoy, y los días 60 y 61 (COI-27.2, COI-27.3);
    - pago parcial, confirmación y descarte (COI-27.5);
    - datos de otra persona, que no aparecen.
  - `GetDashboardValidatorTests`: sin fecha, y con ayer, hoy, mañana, anteayer y pasado mañana en UTC (COI-26.5). Los de las dos consultas de transacciones siguen pasando sin cambios.
  - Se eliminan los tests de `Summary/`.
- **Arquitectura:** `DomainEventHandlers_Should_BeSealed` y `DomainEventHandlers_Should_HaveEventHandlerSuffix` aceptan que no haya ninguno. El resto de selectores sigue exigiendo al menos un tipo.
- **Verificación manual** (en una base desechable, porque los tests de Application usan una base simulada y no prueban el SQL):
  - Aplicar la migración, revertirla con `Down` y volver a aplicarla.
  - Recorrer por HTTP los 15 criterios, y pedir el dashboard con una fecha inválida y sin sesión.
  - Comprobar que `Spent` coincide con el plan del mes (fijos, variables, no presupuestado y ocasional) y con la suma directa de las transacciones.
  - Pagar, anular y deshacer un pago, y comprobar que no se escriben eventos de transacciones en `coinly.outbox_messages` y que el job sigue funcionando.
  - Abrir Swagger: los nombres de los registros nuevos no chocan con otros.

## 10. Riesgos y preguntas abiertas

- **Contrato de la API:** la respuesta cambia por completo y sin versionar. Una web anterior que siga desplegada se queda sin dashboard. Hay que enviar el contrato a la web al aprobar este spec, y avisarla cuando esté en `staging`.
- **Consultas agrupadas:** agrupan por la moneda de un `Money` y por datos de otras tablas, y los tests no prueban que PostgreSQL las acepte. Se comprueban en la verificación manual.
- **Cifras de un mismo instante:** las cinco consultas van seguidas, pero no en una transacción. Un pago hecho justo entre la primera y la segunda daría una respuesta descuadrada, que se corrige al volver a consultar.
- **Outbox sin manejadores:** el job seguirá consultando la tabla para marcar como procesados los eventos de usuario. Si los recordatorios no llegan a hacerse, habrá que decidir si se retira.
- **Preguntas abiertas:** ninguna.
