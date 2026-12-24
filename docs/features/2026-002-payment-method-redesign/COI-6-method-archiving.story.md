# Archivar y reactivar métodos de pago sin perder el historial — Historia

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-6
**Feature:** `docs/features/2026-002-payment-method-redesign/feature.md`
**Spec:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.design.md`

## Historia

**Como** persona que deja de usar una tarjeta o una cuenta, **quiero** archivar sus métodos de pago y poder reactivarlos, **para** mantener mi lista limpia sin perder el historial de lo que pagué con ellos.

## Criterios de aceptación

1. **Dado** que tengo el método activo "Visa", **cuando** lo archivo, **entonces** deja de aparecer en mi lista y lo veo si pido también los archivados. Si intento registrar un gasto con él, editarlo o marcarlo como método por defecto, recibo un 400.
2. **Dado** que tengo gastos registrados con "Visa", unos pagados y otros pendientes, **cuando** la archivo, **entonces** todos siguen mostrando "Visa" y puedo pagar los pendientes con normalidad.
3. **Dado** que "Visa" es mi método por defecto, **cuando** la archivo, **entonces** me quedo sin método por defecto hasta que elija otro. Al reactivarla, no recupera esa marca.
4. **Dado** que archivé un método, **cuando** lo reactivo, **entonces** vuelve a mi lista y puedo usarlo en gastos nuevos. Si es de contado y su wallet ya se eliminó, recibo un 400, salvo que indique otro wallet activo mío al reactivarlo.
5. **Dado** que otra persona tiene sus propios métodos de pago y wallets, **cuando** intento archivar o reactivar uno de sus métodos, o reactivar el mío con uno de sus wallets, **entonces** recibo un 404, igual que si no existiera.

## Notas

- Archivar reemplaza a eliminar: no hay eliminación definitiva de métodos de pago.
- Un método archivado no impide eliminar su wallet. Solo lo impiden los activos (COI-5, criterio 4).
- El nuevo wallet se indica al reactivar porque un método archivado no se puede editar. Concreta la decisión del feature sobre los métodos de contado cuyo wallet se eliminó.
- Archivar y reactivar van en la misma historia, como en COI-2: reactivar es deshacer la misma acción.
- Fuera de alcance: archivar wallets, que se siguen eliminando como hoy.
- **Depende de** `docs/features/2026-002-payment-method-redesign/COI-5-cash-and-credit-methods.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Archivar y reactivar métodos de pago conservando el historial |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Métodos de Pago |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
