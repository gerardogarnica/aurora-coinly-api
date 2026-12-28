# Planificar un ingreso o un gasto que aún no ocurre — Historia

**Fecha:** 2026-12-25
**Estado:** Implementado
**Tickets:** COI-16
**Feature:** `docs/features/2026-004-transaction-redesign/feature.md`
**Spec:** `docs/features/2026-004-transaction-redesign/transaction-redesign.design.md`

## Historia

**Como** persona que ya sabe qué cobros y pagos se acercan, **quiero** planificarlos antes de que ocurran, **para** tenerlos a la vista sin que se mezclen con lo que ya pasó.

## Criterios de aceptación

1. **Dado** que mi seguro vence en dos semanas, **cuando** planifico un gasto con descripción, subcategoría, monto estimado y fecha prevista, **entonces** lo veo como planificado en mi lista, en esa fecha. Puedo indicar o no con qué método lo pagaré. Un ingreso, como mi sueldo, se planifica igual y puedo indicar o no a qué wallet llegará.
2. **Dado** que tengo un ingreso y un gasto planificados, **cuando** consulto mis wallets y su historial, el resumen mensual, mis presupuestos y el dashboard, **entonces** todo está igual que antes de planificarlos.
3. **Dado** que tengo una transacción planificada, **cuando** cambio cualquiera de sus datos, incluso para quitar el método o el wallet, **entonces** sigue planificada con los datos nuevos. **Cuando** la descarto, desaparece de mi lista y consultarla devuelve un 404.
4. **Dado** que quiero planificar o cambiar una planificada, **cuando** indico una fecha prevista pasada, un monto que no es mayor que cero, una subcategoría del otro tipo (ingreso o gasto), o una subcategoría, un método o un wallet archivados, **entonces** recibo un 400 y nada cambia. También recibo un 400 si intento pagar, anular o deshacer el pago de una planificada, o descartar una que no lo está.
5. **Dado** que otra persona tiene sus propias transacciones, subcategorías, métodos y wallets, **cuando** intento cambiar o descartar una de sus planificadas, o usar en la mía una de sus subcategorías, métodos o wallets, **entonces** recibo un 404, igual que si no existiera.

## Notas

- **Saldo y moneda:** no se comprueban al planificar, sino al confirmar. Se puede planificar un gasto mayor que el saldo de hoy.
- **Datos que ya tenía:** al cambiar una planificada puede conservar una fecha prevista que ya pasó, o una subcategoría, un método o un wallet que se archivó después. Solo se rechaza elegir uno así.
- **No impide archivar:** se puede archivar un wallet, un método o una subcategoría aunque los use una planificada. Al confirmarla habrá que elegir otro.
- **Ingreso o gasto:** el tipo no se puede cambiar, como en COI-15.
- **Recurrencia y número de cuota:** desaparecen aquí. Hoy no se usan, y lo que ya se sabe que va a ocurrir se anota planificándolo.
- **Fuera de alcance:**
  - historia 5: confirmar la planificada cuando ocurre;
  - historia 6: filtrar por estado y señalar las que ya pasaron de fecha;
  - planificar transferencias y repetir una planificada cada mes: siguiente fase, con las recurrentes;
  - ver lo planificado en el dashboard: su rediseño.
- **Dependencias:** ninguna. La historia 5 depende de esta.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Planificar, cambiar y descartar ingresos y gastos que aún no ocurren, sin afectar saldos ni presupuestos |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Transacciones |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
