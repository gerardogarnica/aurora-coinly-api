# Planificar los aportes a mis fondos de ahorro — Historia

**Fecha:** 2026-12-28
**Estado:** Implementado
**Tickets:** COI-23
**Feature:** `docs/features/2026-005-budget-redesign/feature.md`
**Spec:** `docs/features/2026-005-budget-redesign/budget-redesign.design.md`

## Historia

**Como** persona que ahorra para emergencias, una meta o el largo plazo, **quiero** fijar cuánto aportar al mes a cada wallet de ahorro, **para** reservar ese dinero antes de gastarlo y comprobar que lo aparté.

## Criterios de aceptación

1. **Dado** que "Emergencia" e "Inversión" son wallets de ahorro en USD, **cuando** en marzo les fijo 400 y 250 USD al mes, **entonces** veo esos aportes y su suma por moneda en marzo y en cada mes posterior. Puedo cambiar el monto desde un mes o indicar el último, y los meses anteriores no cambian.
2. **Dado** que "Emergencia" tiene un aporte de 400 USD, **cuando** en marzo le transfiero 300 USD desde "Banco" y luego saco 50 USD, **entonces** veo 300 USD aportados, 100 USD por aportar y, aparte, 50 USD retirados. Si le transfiero 450 USD, veo que aporté 50 USD de más.
3. **Dado** que consulto lo aportado, **cuando** el wallet recibe un ingreso directo, como unos intereses, **entonces** cuenta. No cuentan el saldo inicial, los ajustes, lo que llega de otro wallet de ahorro ni un ingreso anulado.
4. **Dado** que un wallet tiene un aporte, **cuando** lo archivo, **entonces** el aporte termina en el mes en curso. **Cuando** cambio su propósito a gastos ocasionales, termina en el mes anterior; con cualquier otro propósito, sigue igual. Los meses anteriores no cambian.
5. **Dado** que quiero fijar un aporte, **cuando** el wallet es de uso diario, está archivado o es para gastos ocasionales, el monto no es mayor que cero o el mes ya pasó, **entonces** recibo un 400; si ya tiene un aporte en esos meses, un 409. Si el wallet o el aporte es de otra persona, recibo un 404.

## Notas

- **Lo retirado se muestra aparte y no resta.** Usar el fondo para una emergencia no significa que no se haya aportado. Tiene un límite aceptado: si la persona aporta y saca el dinero a los dos días, el aporte figura como cumplido, con el retiro al lado. Resuelve una pregunta abierta del feature.
- **Un wallet para gastos ocasionales no lleva aporte propio:** sale de las metas anuales (historia 4), y contarlo dos veces inflaría el plan.
- **Mover dinero entre dos wallets de ahorro no es ahorro nuevo.** Es la misma regla que ya se decidió para el dashboard en `docs/features/2026-003-wallet-redesign/feature.md`.
- **El aporte va en la moneda del wallet.**
- **Fuera de alcance:** cuánto falta para completar un fondo y en qué fecha ("Savings goals", en el roadmap), y transferir automáticamente.
- **Dependencias:** ninguna; se apoya en los wallets de ahorro (COI-9) y las transferencias (COI-10). La historia 6 depende de esta.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Planificar el aporte mensual a cada wallet de ahorro y compararlo con lo aportado |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería de Presupuestos |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
