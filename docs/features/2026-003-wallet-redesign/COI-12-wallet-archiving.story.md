# Archivar y reactivar wallets sin perder el historial — Historia

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-12
**Feature:** `docs/features/2026-003-wallet-redesign/feature.md`
**Spec:** `docs/features/2026-003-wallet-redesign/wallet-redesign.design.md`

## Historia

**Como** persona que cierra una cuenta o termina de usar un fondo, **quiero** archivar su wallet y poder reactivarlo, **para** mantener mi lista limpia sin perder lo que pasó por él.

## Criterios de aceptación

1. **Dado** que "Viaje" tiene saldo cero y ningún método de pago de contado activo lo usa, **cuando** lo archivo, **entonces** deja de aparecer en mi lista y en el dashboard, y lo veo en la lista si pido también los archivados. Su historial y las transacciones que lo usan se siguen consultando igual.
2. **Dado** que "Banco" tiene un saldo distinto de cero, a favor o en contra, o lo usa el método de contado activo "Débito", **cuando** intento archivarlo, **entonces** recibo un 400 que dice cuál es el motivo, y sigue activo. Puedo archivarlo después de dejar su saldo en cero y de archivar "Débito" o asignarle otro wallet de uso diario.
3. **Dado** que "Viaje" está archivado, **cuando** intento editarlo, ajustar su saldo, transferir desde o hacia él, registrar en él un ingreso, pagar con él un gasto a crédito, asociarlo a un método de pago o archivarlo otra vez, **entonces** recibo un 400 y nada cambia.
4. **Dado** que "Banco" está archivado, **cuando** lo reactivo, **entonces** vuelve a mi lista con saldo cero y los mismos datos que tenía, y puedo usarlo de nuevo. Los métodos de pago que lo usaban siguen archivados hasta que los reactive. Si el wallet ya estaba activo, recibo un 400.
5. **Dado** que otra persona tiene sus propios wallets, **cuando** intento archivar o reactivar uno de ellos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Archivar reemplaza a eliminar:** no hay eliminación definitiva de wallets. Donde COI-10 y COI-11 dicen "eliminado", pasa a ser "archivado".
- **Métodos de pago archivados:** no impiden archivar su wallet. Un método de contado cuyo wallet está archivado no se puede reactivar sin indicar otro de uso diario, o sin reactivar antes ese wallet.
- **Gastos a crédito pendientes:** no impiden archivar ningún wallet, porque el wallet se elige al pagarlos.
- **Una sola historia:** archivar y reactivar van juntos, como en COI-2 y COI-6, porque reactivar deshace la misma acción.
- **Fuera de alcance:** qué pasa al deshacer un pago cuyo wallet está archivado (reingeniería de transacciones).
- **Depende de** `docs/features/2026-003-wallet-redesign/COI-9-daily-and-savings-wallets.story.md`, `docs/features/2026-003-wallet-redesign/COI-10-wallet-transfers.story.md` y `docs/features/2026-003-wallet-redesign/COI-11-balance-adjustment.story.md`: transferir y ajustar son las formas de dejar el saldo en cero.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Archivar y reactivar wallets con saldo cero y sin métodos de contado activos |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Wallets |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
