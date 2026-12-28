# Encontrar transacciones por wallet, tipo y estado — Historia

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-18
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que ya tiene muchas transacciones registradas, **quiero** filtrarlas por wallet, tipo y estado, **para** encontrar rápido la que busco y ver qué tengo por pagar o por confirmar.

## Criterios de aceptación

1. **Dado** que tengo transacciones de varios wallets, **cuando** filtro la lista por "Banco", por ingresos o por gastos, o por ambas cosas, **entonces** veo solo las que cumplen todo lo que pedí. Se combinan también con los filtros que ya existen: fechas, estado, categoría, subcategoría y método.
2. **Dado** que tengo una transacción anulada, **cuando** consulto la lista sin indicar estado o las transacciones recientes del dashboard, **entonces** no aparece. **Cuando** filtro por el estado "anulada", veo solo las anuladas, y puedo consultar su detalle.
3. **Dado** que tengo un gasto pendiente cuya fecha máxima de pago fue ayer, **cuando** lo veo en la lista o en su detalle, **entonces** aparece señalado como vencido. Si la fecha máxima es hoy, todavía no. Al pagarlo o anularlo, deja de estar señalado.
4. **Dado** que tengo una transacción planificada cuya fecha prevista fue ayer, **cuando** la veo en la lista o en su detalle, **entonces** aparece señalada como atrasada. Si la fecha prevista es hoy, todavía no. Al confirmarla, o al cambiar su fecha por una de hoy o futura, deja de estar señalada.
5. **Dado** que otra persona tiene sus propias transacciones y wallets, **cuando** consulto mi lista, **entonces** nunca veo las suyas. Si filtro por uno de sus wallets, recibo una lista vacía, igual que si no existiera.

## Notas

- **Qué wallet cuenta:** el que recibió o pagó el dinero, o el previsto en un ingreso planificado. Un gasto a crédito pendiente no tiene wallet, así que no aparece al filtrar por uno. Una anulada conserva el suyo.
- **Wallets archivados:** también sirven para filtrar.
- **Rango de fechas:** sigue siendo necesario, como hoy. Una vencida o atrasada solo aparece si su fecha está dentro del rango.
- **Transferencias y ajustes:** no aparecen, porque no son transacciones. Se ven en el historial de cada wallet.
- **Fuera de alcance:**
  - buscar por texto o por monto, y dividir la lista en páginas;
  - filtrar solo las vencidas o las atrasadas;
  - señalarlas en el dashboard: su rediseño;
  - avisar de ellas: "Reminders and notifications" en el roadmap.
- **Depende de** `docs/features/2026-004-transaction-redesign/COI-13-transaction-voiding.story.md`, que define las anuladas, y de `docs/features/2026-004-transaction-redesign/COI-16-transaction-planning.story.md`, que define las planificadas.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Filtrar transacciones por wallet y tipo, ocultar las anuladas y señalar las vencidas y atrasadas |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
