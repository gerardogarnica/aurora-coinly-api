# Reingeniería de métodos de pago (Coinly 2.0) — Feature

**Fecha:** 2026-12-23
**Estado:** Implementado
**Milestone:** Reingeniería de Métodos de Pago
**Historias:** `docs/features/2026-002-payment-method-redesign/COI-5-cash-and-credit-methods.story.md`, `docs/features/2026-002-payment-method-redesign/COI-6-method-archiving.story.md`, `docs/features/2026-002-payment-method-redesign/COI-7-cash-expense.story.md`, `docs/features/2026-002-payment-method-redesign/COI-8-credit-expense.story.md`

## 1. Problema

Un método de pago (`src/Aurora.Coinly.Domain/Methods/PaymentMethod.cs`) pide hoy datos que aportan poco: si permite recurrencia (`AllowRecurring`), si se marca pagado solo (`AutoMarkAsPaid`) y los días máximos para revertir (`MaxDaysToReverse`). Además siempre exige un wallet, aunque una tarjeta de crédito no saque dinero de ninguno al comprar.

Tampoco dice lo más importante: si lo que se paga con él ya salió del bolsillo o todavía se debe. Al registrar un gasto, la persona tiene que indicar a mano si está pagado, aunque el método ya debería decirlo.

Este feature es el segundo paso de **Coinly 2.0**, después de la reingeniería de categorías (`docs/features/2026-001-category-redesign/feature.md`), y como ella no migra los datos actuales.

## 2. Usuarios afectados

Quien paga unas cosas al momento (efectivo, débito, transferencia) y otras a crédito, y quiere distinguir lo que ya pagó de lo que aún debe.

## 3. Valor esperado

- Crear un método de pago es más simple: solo pide lo que corresponde a su tipo.
- Registrar un gasto pide menos datos: el método ya dice si queda pagado o pendiente y, si es de contado, de qué wallet sale.

Se notaría en que la lista de gastos pendientes coincide con lo que la persona realmente debe, sin que tenga que marcar bien cada gasto.

## 4. Alcance

**Dentro:**
- Cada método de pago es de **contado** o de **crédito**. El tipo se elige al crearlo y no cambia después.
- **Contado:** el wallet es obligatorio. Un gasto de contado queda pagado al registrarlo y sale de ese wallet; si no hay saldo suficiente, no se registra, salvo que el wallet permita saldo negativo.
- **Crédito:** no tiene wallet. Un gasto a crédito queda pendiente, y el wallet se elige al pagarlo.
- El día de pago sugerido y el día de corte (`SuggestedPaymentDay`, `StatementCutoffDay`) se mantienen solo en los métodos de crédito, donde son obligatorios: con ellos se calcula la fecha máxima de pago de cada gasto.
- La fecha máxima de pago se calcula bien en los meses cortos: si el día de pago no existe en ese mes, es el último día del mes. Hoy, con día de pago 31, registrar un gasto falla cuando el mes tiene menos días.
- Desaparecen `AllowRecurring`, `AutoMarkAsPaid` y `MaxDaysToReverse`. Deshacer un pago deja de tener límite de días.
- La persona archiva y reactiva sus métodos de pago, igual que sus categorías. Archivar reemplaza a eliminar: un método archivado no se puede usar en gastos nuevos, pero los gastos que ya lo usan lo conservan como histórico.

**Fuera de alcance:**
- Migrar los métodos de pago y transacciones actuales: no se hará. Coinly 2.0 empieza de cero.
- Compras en cuotas, límite de crédito, intereses y pago mínimo: otro feature, si se decide hacerlo.
- El estado de cuenta de una tarjeta como elemento propio: se siguen pagando una o varias transacciones a la vez.
- Anular un gasto de contado registrado por error y corregir "deshacer pago" en los gastos a crédito y en los ingresos, de modo que repongan el saldo, el resumen mensual y el presupuesto: feature de reingeniería de transacciones, que debe estar listo antes de lanzar Coinly 2.0. Mientras tanto, deshacer el pago de un gasto de contado se rechaza.
- Catálogo inicial sugerido de métodos de pago: más adelante, si hace falta.

## 5. Prioridad y tamaño

- **Prioridad:** Alta. Fija qué está pagado y qué se debe, algo que conviene tener resuelto antes del feature de presupuestos.
- **Tamaño:** L (4 historias).

## 6. Historias candidatas

1. Definir mis métodos de pago de contado y de crédito.
2. Archivar y reactivar métodos de pago sin perder el historial.
3. Registrar un gasto de contado que queda pagado al momento.
4. Registrar un gasto a crédito que queda pendiente, con su fecha máxima de pago.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño L. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería de Métodos de Pago |
| Descripción | Segundo paso de Coinly 2.0: métodos de pago de contado (con wallet, el gasto queda pagado al registrarlo) o de crédito (sin wallet, el gasto queda pendiente con su fecha máxima de pago). Se archivan y reactivan como las categorías. Quita la recurrencia, el marcado automático como pagado y los días para revertir. |
| Color | — |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

Ninguna. Las que había quedaron resueltas al aprobar el feature, y las historias las recogen en sus criterios:

- Al archivar el método por defecto, deja de serlo y la persona elige otro cuando quiera; reactivarlo no le devuelve esa marca.
- Un método de contado cuyo wallet ya se eliminó no se puede reactivar hasta asignarle otro wallet.
- Un wallet que usa un método de contado activo no se puede eliminar; primero se archiva el método o se le asigna otro wallet.
- Contado y crédito son los únicos tipos: lo que distingue a un método es si el dinero sale al momento o después. El instrumento (efectivo, tarjeta, transferencia) no se registra aparte; lo dice el nombre del método.
