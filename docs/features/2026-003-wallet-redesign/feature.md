# Reingeniería de wallets (Coinly 2.0) — Feature

**Fecha:** 2026-12-23
**Estado:** Implementado
**Milestone:** Reingeniería de Wallets
**Historias:** `docs/features/2026-003-wallet-redesign/COI-9-daily-and-savings-wallets.story.md`, `docs/features/2026-003-wallet-redesign/COI-10-wallet-transfers.story.md`, `docs/features/2026-003-wallet-redesign/COI-11-balance-adjustment.story.md`, `docs/features/2026-003-wallet-redesign/COI-12-wallet-archiving.story.md`

## 1. Problema

Un wallet (`src/Aurora.Coinly.Domain/Wallets/Wallet.cs`) guarda hoy dos saldos, el disponible y el de ahorro, y la persona mueve dinero de uno a otro dentro del mismo wallet. Así se mezclan el dinero del día a día y el que está guardado, aunque en la realidad suelan estar en cuentas distintas. El tipo (`Bank`, `Cash`, `EMoney`) no ayuda a separarlos: es una etiqueta que no cambia nada.

Además, algunas operaciones dejan saldos que no son de fiar:

- Una transferencia puede mover más dinero del que hay aunque el wallet no permita saldo negativo, y acepta wallets eliminados o el mismo wallet como origen y destino.
- Se puede eliminar un wallet con dinero, y ese dinero desaparece del balance total.
- Si el saldo no coincide con el real, solo se corrige registrando un ingreso o un gasto que nunca existió.

Este feature es el tercer paso de **Coinly 2.0**, después de las reingenierías de categorías (`docs/features/2026-001-category-redesign/feature.md`) y de métodos de pago (`docs/features/2026-002-payment-method-redesign/feature.md`), y como ellas no migra los datos actuales.

## 2. Usuarios afectados

Quien reparte su dinero entre efectivo, cuentas bancarias y billeteras digitales (DeUna, Peigo, PayPal), y además guarda fondos que no quiere gastar en el día a día: un fondo de emergencia, dinero para gastos ocasionales, un viaje, una póliza o una inversión.

## 3. Valor esperado

- Saber cuánto dinero hay en cada lugar, con un único saldo por wallet.
- Distinguir el dinero que se puede gastar del que está ahorrado, y saber para qué se ahorra.
- La base para el feature de presupuestos, que necesita saber qué dinero está reservado y con qué propósito.

Se notaría en que el saldo de cada wallet coincide con el real y en que el ahorro no se gasta por accidente.

## 4. Alcance

**Dentro:**

*Tipos y saldo*
- Cada wallet tiene un único saldo actual. Desaparecen el saldo disponible, el de ahorro y las acciones de asignar dinero a uno u otro.
- Cada wallet es de **uso diario** o de **ahorro**. El tipo se elige al crearlo y no cambia después.
- El lugar donde está el dinero (efectivo, banco, billetera digital) no se registra aparte: lo dicen el nombre y el icono. Un wallet lleva icono además de color.
- **Uso diario:** paga gastos, al momento o a crédito, y puede permitir saldo negativo.
- **Ahorro:** no paga gastos, no se asocia a métodos de pago y no permite saldo negativo. Para gastar ese dinero, primero se transfiere a un wallet de uso diario.
- Los dos tipos reciben ingresos: por ejemplo, los intereses de una póliza entran en su wallet de ahorro.
- Un wallet de ahorro lleva siempre un **propósito**, que se puede cambiar: fondo de emergencia, gastos ocasionales, meta concreta, largo plazo e inversión, o ahorro general. La lista es fija y se podrá ampliar más adelante.
- Un fondo es un wallet. Si dos fondos están en la misma cuenta del banco, son dos wallets.
- Un método de pago de contado solo se puede asociar a un wallet de uso diario, tanto al crearlo como al editarlo o reactivarlo.

*Transferencias e historial*
- Ahorrar o disponer de lo ahorrado es transferir entre wallets. Se permite entre cualquier combinación de tipos, siempre que los wallets sean distintos, estén activos y tengan la misma moneda.
- Una transferencia respeta el saldo del origen: si no alcanza, no se registra, salvo que sea un wallet de uso diario que permita saldo negativo.
- El historial muestra el monto de cada operación, sin el saldo que quedó. Distingue saldo inicial, ingreso, gasto, transferencia y ajuste, y en una transferencia dice cuál es el otro wallet.

*Ajuste de saldo*
- La persona indica el saldo real de un wallet y la diferencia queda en su historial como un ajuste. No cuenta como ingreso ni como gasto, ni afecta al resumen mensual o a los presupuestos.

*Archivar*
- La persona archiva y reactiva sus wallets, igual que sus categorías y métodos de pago. Archivar reemplaza a eliminar.
- Solo se puede archivar un wallet con **saldo cero** y **sin métodos de pago de contado activos**. Antes, la persona transfiere o ajusta el saldo, y archiva el método o le asigna otro wallet de uso diario.
- Un wallet archivado no se puede editar, transferir, ajustar, usar para pagar o recibir ingresos, ni asociar a un método de pago. Conserva su historial, que se puede seguir consultando, y las transacciones que lo usan.
- Reactivar un wallet lo devuelve con saldo cero y no reactiva los métodos de pago que lo usaban.

*Catálogo inicial de categorías*
- Desaparece la categoría de gasto "Ahorro e inversión", con sus subcategorías Ahorro, Fondo de emergencia e Inversiones: ahorrar es una transferencia, no un gasto. "Bienes raíces" pasa a "Finanzas e impuestos".

*Dashboard, mientras llega su rediseño*
- Solo se adapta a que cada wallet tiene un único saldo: se mantienen el balance total y la lista de wallets.
- Las cifras de ahorro (la tarjeta y la columna de la tendencia mensual) se retiran. Hoy las alimenta la asignación a ahorro, que desaparece, y se quedarían congeladas.

**Fuera de alcance:**
- Migrar los wallets actuales: no se hará. Coinly 2.0 empieza de cero.
- Ver en el dashboard cuánto hay disponible y cuánto ahorrado: feature de rediseño del dashboard. Ya está decidido qué debe mostrar:
  - el balance separa lo disponible (uso diario) de lo ahorrado (ahorro);
  - el ahorro del mes es lo que entró menos lo que salió de los wallets de ahorro, sin contar saldos iniciales, ajustes ni transferencias entre ellos;
  - solo se suman los wallets en USD hasta que exista multimoneda. Hoy el balance total suma USD y EUR como si fueran lo mismo.
- "Disponible real" (lo disponible menos lo que se debe a crédito): con el dashboard ampliado, en el roadmap.
- Monto objetivo, fecha y progreso de un fondo: "Savings goals" en el roadmap, después de presupuestos.
- Transferir entre monedas distintas: "Multi-currency" en el roadmap.
- Vencimiento y tasa de una póliza: con los recordatorios, en el roadmap. Los rendimientos se registran a mano, como ingreso o como ajuste.
- Anular una transferencia o un ajuste: se corrige con una transferencia inversa u otro ajuste.
- Comisión dentro de una transferencia: no se hará; se registra como un gasto aparte.
- Banco o número de cuenta: no se hará; bastan el nombre y las notas.
- Anular gastos de contado y corregir "deshacer pago": feature de reingeniería de transacciones, que debe estar listo antes de lanzar Coinly 2.0.

### Reglas ya implementadas que cambian

Este feature modifica reglas de las reingenierías de categorías y de métodos de pago. Sus documentos son un registro histórico y no se editan; las historias de este feature recogen la regla nueva.

| Dónde | Regla actual | Regla nueva |
|---|---|---|
| Feature 2026-001, spec del catálogo inicial, supuesto 2 | "Ahorro e inversión" es una categoría de gasto del catálogo | Sale del catálogo, y "Bienes raíces" pasa a "Finanzas e impuestos" |
| Feature 2026-002 y COI-5, criterio 4 | Un wallet que usa un método de contado activo no se puede eliminar; primero se archiva el método o se le asigna otro wallet | Se aplica a archivar, y además el saldo debe ser cero. El otro wallet debe ser de uso diario |
| COI-5, criterios 1 y 3 | Un método de contado acepta cualquier wallet propio no eliminado | Solo uno de uso diario no archivado |
| COI-6, criterio 4 | Un método de contado cuyo wallet se eliminó no se reactiva sin indicar otro wallet activo | Igual con un wallet archivado, y el otro debe ser de uso diario. Si el wallet se reactivó antes, el método puede volver con él |
| COI-6, notas | Un método archivado no impide eliminar su wallet; los wallets no se archivan | Un método archivado no impide archivar su wallet |
| COI-7, notas | El ahorro no cuenta como saldo para pagar; solo se usa el disponible | El wallet tiene un único saldo, y uno de ahorro no paga |
| COI-8, criterio 3 | Un gasto a crédito se paga desde cualquier wallet propio | Solo desde uno de uso diario |

## 5. Prioridad y tamaño

- **Prioridad:** Alta. Presupuestos necesita saber qué dinero es ahorro y para qué, así que este feature va antes.
- **Tamaño:** L (4 historias).

## 6. Historias candidatas

1. Definir mis wallets de uso diario y de ahorro.
2. Transferir dinero entre wallets y reconocerlo en el historial.
3. Ajustar el saldo de un wallet al real.
4. Archivar y reactivar wallets sin perder el historial.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño L. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería de Wallets |
| Descripción | Tercer paso de Coinly 2.0: cada wallet tiene un único saldo y es de uso diario (paga gastos) o de ahorro (con un propósito, sin pagar gastos). Ahorrar pasa a ser una transferencia entre wallets. El historial muestra solo el monto de cada operación, el saldo se puede ajustar al real y los wallets se archivan y reactivan. Base para el feature de presupuestos. |
| Color | Fuchsia |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

Ninguna. Las dos que había quedaron resueltas al aprobar el feature:

- La categoría "Ahorro e inversión" sale del catálogo inicial, dentro de la historia 1. Quien registrara su ahorro como gasto vería bajar su dinero sin que llegue a ningún wallet de ahorro.
- Las cifras de ahorro del dashboard se retiran hasta su rediseño.
