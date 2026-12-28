# Corregir los datos de una transacción — Historia

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-15
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que a veces registra algo con un dato equivocado, **quiero** corregir la transacción, **para** que diga lo que pasó de verdad sin tener que anularla y registrarla de nuevo.

## Criterios de aceptación

1. **Dado** que tengo pendiente un gasto de "Visa" de 30 USD del 10 de marzo, **cuando** cambio su descripción, subcategoría, monto, moneda, fecha, notas o método por "Mastercard", también de crédito, **entonces** sigue pendiente con los datos nuevos y ningún saldo cambia. Si cambié la fecha o el método, su fecha máxima de pago se recalcula.
2. **Dado** que tengo un gasto o un ingreso pagado, **cuando** cambio su descripción, sus notas o su subcategoría, **entonces** veo los datos nuevos, también en el historial del wallet, y ningún saldo cambia. Si intento cambiar su monto, moneda, fecha, método o wallet, recibo un 400 y nada cambia.
3. **Dado** que un gasto pagado en marzo contó en el presupuesto de "Transporte", **cuando** cambio su subcategoría por una de "Vehículo", **entonces**, unos segundos después, deja de contar en el de "Transporte" y cuenta en marzo en el de "Vehículo", si existe. El resumen mensual no cambia, y el dashboard lo muestra en "Vehículo".
4. **Dado** que quiero corregir una transacción, **cuando** elijo una subcategoría archivada o del otro tipo (ingreso o gasto), un método archivado o de contado, o una fecha futura, o la transacción está anulada, **entonces** recibo un 400 y nada cambia.
5. **Dado** que otra persona tiene sus propias transacciones, subcategorías y métodos, **cuando** intento corregir una de sus transacciones, o usar en la mía una de sus subcategorías o métodos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Corregir lo demás en una pagada:** si el monto, la fecha, el método o el wallet están mal, se anula y se registra otra (COI-13). En un gasto a crédito, también se puede deshacer el pago, corregirlo y volver a pagarlo (COI-14).
- **Datos archivados que ya tenía:** si la subcategoría o el método se archivaron después de registrar la transacción, puede conservarlos. Solo se rechaza elegir uno archivado.
- **Ingreso o gasto:** el tipo no se puede cambiar.
- **Sin rastro de los cambios:** se ve solo el dato actual, no el anterior.
- **Fuera de alcance:** editar una planificada (historia 4) y corregir varias transacciones a la vez.
- **Depende de** `docs/features/2026-004-transaction-redesign/COI-13-transaction-voiding.story.md`, que define cómo un monto deja de contar en el presupuesto en que contó.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Corregir los datos de una transacción pendiente o pagada según su estado |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
