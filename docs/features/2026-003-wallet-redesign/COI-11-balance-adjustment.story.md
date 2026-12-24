# Ajustar el saldo de un wallet al real — Historia

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-11
**Feature:** `docs/features/2026-003-wallet-redesign/feature.md`
**Spec:** `docs/features/2026-003-wallet-redesign/wallet-redesign.design.md`

## Historia

**Como** persona que compara sus wallets con el dinero que realmente tiene, **quiero** indicar el saldo real de un wallet, **para** que Coinly coincida con la realidad sin inventar ingresos ni gastos.

## Criterios de aceptación

1. **Dado** que "Efectivo" tiene 100 USD y en mi billetera cuento 85 USD, **cuando** ajusto su saldo a 85 USD, **entonces** queda en 85 USD, y mis ingresos, mis gastos y mis presupuestos no cambian. Funciona igual si el saldo real es mayor, si es cero, y con un wallet de ahorro, por ejemplo una inversión que subió de valor.
2. **Dado** que ajusté "Efectivo" de 100 a 85 USD con la nota "Gastos menores sin registrar", **cuando** consulto su historial, **entonces** veo un ajuste de -15 USD con la fecha de hoy y esa nota. La nota es opcional.
3. **Dado** que "Banco" es de uso diario y permite saldo negativo, **cuando** ajusto su saldo a -50 USD, **entonces** queda en -50 USD. Si no permite saldo negativo, o es un wallet de ahorro, recibo un 400 y nada cambia.
4. **Dado** que "Efectivo" tiene 85 USD, **cuando** intento ajustarlo a 85 USD, o el wallet está eliminado, **entonces** recibo un 400 y su historial no cambia.
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento ajustar uno de ellos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Se indica el saldo, no la diferencia:** la persona dice cuánto hay y Coinly calcula el ajuste.
- **Siempre con fecha de hoy:** el saldo real es el de este momento, así que a la persona no se le pide fecha. La app envía su día local.
- **Moneda:** la del wallet; no se indica.
- **Ajuste equivocado:** se corrige con otro ajuste. No se editan ni se anulan.
- **Intereses y rendimientos:** la persona elige. Si quiere verlos como ingreso, registra un ingreso; si solo quiere cuadrar el saldo, un ajuste.
- **Wallets archivados:** cuando existan (historia 4 del feature), tampoco se podrán ajustar. Ajustar a cero es una de las formas de dejar un wallet listo para archivar.
- **Fuera de alcance:** que los ajustes cuenten en el ahorro del mes; ya está decidido que no (rediseño del dashboard).
- **Depende de** `docs/features/2026-003-wallet-redesign/COI-9-daily-and-savings-wallets.story.md` y de `docs/features/2026-003-wallet-redesign/COI-10-wallet-transfers.story.md`, que define cómo se ve el historial.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ajustar el saldo de un wallet al real y dejar la diferencia en su historial |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Wallets |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
