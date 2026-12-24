# Transferir dinero entre wallets y reconocerlo en el historial — Historia

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-10
**Feature:** `docs/features/2026-003-wallet-redesign/feature.md`
**Spec:** `docs/features/2026-003-wallet-redesign/wallet-redesign.design.md`

## Historia

**Como** persona que guarda su dinero en varios wallets, **quiero** transferir dinero de uno a otro, **para** ahorrar o disponer de lo ahorrado sin que se confunda con un ingreso o un gasto.

## Criterios de aceptación

1. **Dado** que "Banco" tiene 500 USD y "Emergencia" 100 USD, **cuando** transfiero 200 USD de "Banco" a "Emergencia", **entonces** quedan con 300 USD cada uno, y mis ingresos, mis gastos y mis presupuestos no cambian. Funciona igual entre cualquier combinación de wallets de uso diario y de ahorro.
2. **Dado** que "Emergencia" tiene 300 USD, **cuando** intento transferir 400 USD desde él, **entonces** recibo un 400 y ningún saldo cambia. Si el origen es de uso diario y permite saldo negativo, la transferencia se registra y su saldo queda en negativo.
3. **Dado** que quiero transferir, **cuando** el origen y el destino son el mismo wallet, tienen monedas distintas, alguno está eliminado, el monto no es mayor que cero o la fecha es futura, **entonces** recibo un 400 y ningún saldo cambia.
4. **Dado** que en "Banco" hay un saldo inicial, un ingreso, un gasto y una transferencia a "Emergencia", **cuando** consulto su historial entre dos fechas, **entonces** veo cada operación de ese periodo con su tipo, su fecha, su descripción y su monto, positivo si entró y negativo si salió, sin el saldo que quedó. La transferencia dice que el otro wallet es "Emergencia", y en el historial de "Emergencia" dice que es "Banco".
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento transferir desde o hacia uno de ellos, o consultar su historial, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Corrige comportamientos actuales:** hoy se puede transferir más de lo que hay, con un wallet eliminado o hacia el mismo wallet, y la fecha no se comprueba.
- **Nombre del otro wallet:** el historial muestra siempre el actual, aunque se haya renombrado después de la transferencia.
- **Corregir una transferencia equivocada:** se hace otra en sentido contrario. No se editan ni se anulan.
- **Wallets archivados:** cuando existan (historia 4 del feature), tampoco podrán transferir ni recibir.
- **Fuera de alcance:** transferir entre monedas distintas, incluir una comisión (se registra como un gasto aparte), los ajustes de saldo (historia 3) y calcular el ahorro del mes (rediseño del dashboard).
- **Depende de** `docs/features/2026-003-wallet-redesign/COI-9-daily-and-savings-wallets.story.md`.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Transferir dinero entre wallets respetando el saldo y verlo en el historial de ambos |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Wallets |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
