# Definir mis wallets de uso diario y de ahorro — Historia

**Fecha:** 2026-12-24
**Estado:** Implementado
**Tickets:** COI-9
**Feature:** `docs/features/2026-003-wallet-redesign/feature.md`
**Spec:** `docs/features/2026-003-wallet-redesign/wallet-redesign.design.md`

## Historia

**Como** persona que reparte su dinero entre lo que gasta día a día y lo que guarda, **quiero** definir cada wallet como de uso diario o de ahorro, **para** saber cuánto tengo en cada lugar y no gastar por accidente lo que estoy ahorrando.

## Criterios de aceptación

1. **Dado** que tengo una cuenta con 500 USD para mis gastos, **cuando** creo el wallet de uso diario "Banco" con ese saldo, un icono y un color, **entonces** lo veo en mi lista y en el dashboard con un único saldo de 500 USD. Puedo indicar si permite saldo negativo. Si envío un propósito, o falta el tipo o el icono, recibo un 400.
2. **Dado** que guardo dinero para imprevistos, **cuando** creo el wallet de ahorro "Emergencia" con el propósito "fondo de emergencia", **entonces** lo veo en mi lista como de ahorro y con su propósito. Si falta el propósito, no es uno de la lista o indico que permite saldo negativo, recibo un 400.
3. **Dado** que ya tengo "Banco" y "Emergencia", **cuando** los edito, **entonces** puedo cambiar el nombre, el icono, el color y las notas de ambos, si "Banco" permite saldo negativo y el propósito de "Emergencia". El tipo, la moneda y el saldo no se cambian al editar. Si el wallet que intento ver o editar es de otra persona, recibo un 404, igual que si no existiera.
4. **Dado** que "Emergencia" es de ahorro, **cuando** intento usarlo en un método de pago de contado (al crearlo, editarlo o reactivarlo) o pagar con él un gasto a crédito, **entonces** recibo un 400 y nada cambia. En cambio, si registro en él un ingreso, su saldo sube.
5. **Dado** que no tengo categorías, **cuando** cargo el catálogo sugerido, **entonces** ya no aparece la categoría de gasto "Ahorro e inversión", y "Bienes raíces" está en "Finanzas e impuestos".

## Notas

- **Propósitos:** fondo de emergencia, gastos ocasionales, meta concreta, largo plazo e inversión, y ahorro general.
- **Qué desaparece:** los tipos actuales (banco, efectivo, dinero electrónico), los saldos disponible y de ahorro, también en el historial, y las acciones de asignar a uno u otro. Hasta la historia 2, para ahorrar se usa la transferencia que ya existe.
- **Dashboard:** se retiran las cifras de ahorro (tarjeta y tendencia mensual) hasta su rediseño. El balance total se mantiene.
- **Catálogo:** quien ya lo cargó conserva sus categorías sin cambios.
- **Fuera de alcance:**
  - historia 2 del feature: impedir transferencias sin saldo suficiente, que hoy podrían dejar en negativo un wallet de ahorro, y distinguir las operaciones en el historial;
  - historia 3: ajustar el saldo;
  - historia 4: archivar. Hasta entonces, los wallets se eliminan como hoy.
- **Dependencias:** ninguna. Las otras tres historias del feature dependen de esta.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Definir wallets de uso diario y de ahorro (con propósito), con un único saldo |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Wallets |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
