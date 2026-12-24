# Registrar un gasto a crédito que queda pendiente — Historia

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-8
**Feature:** `docs/features/2026-002-payment-method-redesign/feature.md`
**Spec:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.design.md`

## Historia

**Como** persona que compra con tarjeta de crédito, **quiero** que un gasto a crédito quede pendiente con su fecha máxima de pago, **para** saber cuánto debo y hasta cuándo puedo pagarlo.

## Criterios de aceptación

1. **Dado** que "Visa" es de crédito, corta el 20 y se paga el 5, **cuando** registro con ella un gasto del 10 de marzo, **entonces** queda pendiente, sin wallet, con fecha máxima de pago el 5 de abril y sin mover ningún saldo. Si el gasto es del 20 de marzo o de después, hasta fin de mes, la fecha es el 5 de mayo.
2. **Dado** que otra tarjeta corta el 15 y se paga el 31, **cuando** registro un gasto del 10 de abril, **entonces** la fecha máxima es el 30 de abril; si es del 20 de enero, es el último día de febrero. El día de corte se ajusta igual en los meses cortos.
3. **Dado** que tengo un gasto pendiente de "Visa", **cuando** lo pago desde un wallet mío, **entonces** queda pagado y el saldo del wallet baja. Si el wallet está en otra moneda, o no tiene saldo y no permite saldo negativo, recibo un 400 y el gasto sigue pendiente.
4. **Dado** que tengo un gasto a crédito, **cuando** aún está pendiente, **entonces** no cuenta en mi resumen mensual ni en mi presupuesto. Unos segundos después de pagarlo, cuenta en la fecha en que lo pagué.
5. **Dado** que otra persona tiene sus propios métodos, gastos y wallets, **cuando** intento registrar un gasto con uno de sus métodos, pagar uno de sus gastos o pagar el mío desde uno de sus wallets, **entonces** recibo un 404, igual que si no existiera.

## Notas

- Un gasto a crédito siempre nace pendiente: ya no se puede marcar como pagado al registrarlo. Si se paga el mismo día, se registra y luego se paga.
- Un gasto hecho el mismo día del corte pasa al siguiente periodo, como hoy.
- Pagar varios gastos a la vez funciona como hoy: si uno falla, no se paga ninguno.
- El criterio 2 corrige un error actual: con día de pago 31, el registro falla en los meses de menos días. El criterio 3 cubre también el problema de monedas descrito en COI-7.
- El criterio 4 mantiene lo que hace Coinly hoy: una compra de marzo pagada en mayo consume el presupuesto de mayo. Si el presupuesto debe contar el gasto en la fecha de compra se decide en el feature de presupuestos.
- Fuera de alcance: cuotas, intereses, pago mínimo, pagos parciales y escribir a mano la fecha máxima.
- **Depende de** `docs/features/2026-002-payment-method-redesign/COI-5-cash-and-credit-methods.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Registrar un gasto a crédito pendiente con su fecha máxima de pago |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Métodos de Pago |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
