# Registrar un gasto de contado que queda pagado al momento — Historia

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-7
**Feature:** `docs/features/2026-002-payment-method-redesign/feature.md`
**Spec:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.design.md`

## Historia

**Como** persona que paga en efectivo, con débito o por transferencia, **quiero** que un gasto con un método de contado quede pagado al registrarlo, **para** no tener que indicar cada vez que ya lo pagué ni de qué wallet salió.

## Criterios de aceptación

1. **Dado** que "Débito" es de contado y usa el wallet "Banco", con 100 USD disponibles, **cuando** registro un gasto de 30 USD con "Débito", **entonces** el gasto queda pagado con la fecha del gasto, "Banco" baja a 70 USD disponibles y su historial muestra el retiro. Si intento deshacer ese pago, recibo un 400 y el gasto sigue pagado.
2. **Dado** que "Banco" tiene 100 USD disponibles y no permite saldo negativo, **cuando** registro un gasto de 150 USD con "Débito", **entonces** recibo un 400, el gasto no se registra y el saldo no cambia. Si el wallet permite saldo negativo, el gasto se registra y el saldo queda en -50 USD.
3. **Dado** que "Banco" está en USD, **cuando** registro con "Débito" un gasto en otra moneda, **entonces** recibo un 400 y no se registra nada.
4. **Dado** que registré un gasto de contado, **cuando** pasan unos segundos, **entonces** cuenta en el resumen de su mes y, si su categoría tiene presupuesto en esa fecha, también en él.
5. **Dado** que otra persona tiene sus propios métodos de pago, **cuando** intento registrar un gasto con uno de ellos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- Ya no se indica si el gasto está pagado ni de qué wallet sale: lo dice el método. Para pagar desde otro wallet, se usa otro método de contado.
- El ahorro no cuenta como saldo: solo se usa el disponible, como hoy.
- El criterio 3 corrige un probable error actual, visto al leer el código y sin probar: pagar desde un wallet de otra moneda provocaría un error interno en lugar de un 400.
- Fuera de alcance: los gastos a crédito (COI-8) y los ingresos, que siguen como hoy.
- Anular un gasto de contado registrado por error queda para la reingeniería de transacciones, que debe estar lista antes de lanzar Coinly 2.0. Hasta entonces, deshacer su pago se rechaza (criterio 1), porque lo dejaría pendiente sin devolver el dinero al wallet.
- **Depende de** `docs/features/2026-002-payment-method-redesign/COI-5-cash-and-credit-methods.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Registrar un gasto de contado ya pagado desde el wallet de su método |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Métodos de Pago |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
