# Confirmar una transacción planificada — Historia

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-17
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que planificó un cobro o un pago, **quiero** confirmarlo cuando ocurre, con su fecha y su monto reales, **para** que pase a mis cuentas sin tener que registrarlo de nuevo.

## Criterios de aceptación

1. **Dado** que planifiqué para el día 30 mi sueldo de 1.000 USD en "Banco", **cuando** lo confirmo con fecha del 28 y monto de 1.050 USD, **entonces** queda pagado con esos datos, "Banco" sube 1.050 USD y su historial muestra el ingreso. Unos segundos después cuenta en el resumen de ese mes.
2. **Dado** que planifiqué un gasto, **cuando** lo confirmo con un método de contado, **entonces** queda pagado y baja el saldo del wallet de ese método. Unos segundos después cuenta en el resumen y en el presupuesto de su categoría. **Cuando** lo confirmo con uno de crédito, queda pendiente, con su fecha máxima de pago calculada desde la fecha real, y ningún saldo cambia.
3. **Dado** que planifiqué un gasto sin método o un ingreso sin wallet, **cuando** lo confirmo, **entonces** debo indicarlo; si no, recibo un 400. Si ya lo tenía, puedo confirmarlo con otro.
4. **Dado** que tengo una transacción planificada, **cuando** la confirmo sin saldo suficiente en un wallet que no permite saldo negativo, con un wallet en otra moneda, con una subcategoría, un método o un wallet archivados, con una fecha futura o con un monto que no es mayor que cero, **entonces** recibo un 400 que dice el motivo y sigue planificada, sin cambios. También recibo un 400 al confirmar una que no está planificada.
5. **Dado** que otra persona tiene sus propias transacciones, métodos y wallets, **cuando** intento confirmar una de sus planificadas, o la mía con uno de sus métodos o wallets, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Nunca es automático:** aunque llegue la fecha prevista, sigue planificada hasta que la persona la confirma o la descarta.
- **Qué se indica al confirmar:** la fecha, el monto y el método o el wallet. Para cambiar la descripción, la subcategoría (también si se archivó después de planificar), la moneda o las notas, se edita antes (COI-16).
- **Lo previsto no se conserva:** la fecha y el monto reales reemplazan a los previstos. No se guarda la diferencia entre ambos.
- **Después de confirmarla** es una transacción más: se corrige, se anula o se deshace su pago como cualquier otra. No vuelve a estar planificada.
- **Fuera de alcance:**
  - historia 6: señalar las planificadas cuya fecha prevista ya pasó;
  - confirmar varias a la vez;
  - avisar de que se acerca la fecha: "Reminders and notifications" en el roadmap.
- **Depende de** `docs/features/2026-004-transaction-redesign/COI-16-transaction-planning.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Confirmar una transacción planificada con su fecha y monto reales para que cuente en las cuentas |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
