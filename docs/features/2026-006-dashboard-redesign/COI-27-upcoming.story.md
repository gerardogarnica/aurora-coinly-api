# Ver lo que viene: planificados y pagos de crédito — Historia

**Fecha:** 2026-12-29
**Estado:** Implementado
**Tickets:** COI-27
**Feature:** `docs/features/2026-006-dashboard-redesign/feature.md`
**Spec:** `docs/features/2026-006-dashboard-redesign/dashboard-redesign.design.md`

## Historia

**Como** persona que paga con tarjetas y anota lo que espera cobrar o pagar, **quiero** ver en una sola lista lo que viene en los próximos días, **para** tener el dinero listo a tiempo y no olvidar un pago.

## Criterios de aceptación

1. **Dado** que hoy es 10 de marzo, tengo tres compras de 100 USD con "Visa" que vencen el 25 y planifiqué mi sueldo de 1000 USD para el 30, **cuando** consulto el dashboard, **entonces** veo primero un solo pago de "Visa" de 300 USD para el 25 y después el sueldo. De lo planificado veo la descripción, la fecha, el monto, si es ingreso o gasto, y el icono y el color de su categoría.
2. **Dado** que además tengo una compra de 90 USD con "Visa" que venció el 5 de marzo y un gasto planificado para el 8 que no he confirmado, **cuando** consulto el dashboard, **entonces** aparecen al principio, señalados como atrasados. El pago vencido va separado del que vence el 25, y aparece por antiguo que sea.
3. **Dado** que hoy es 10 de marzo, **cuando** consulto el dashboard, **entonces** veo todo lo que tiene fecha hasta el 9 de mayo, 60 días adelante, y nada posterior. Si no hay nada, veo una lista vacía. "Hoy" es la fecha que indico, con las mismas reglas que en COI-26, criterio 5.
4. **Dado** que tengo compras de 300 USD y 40 EUR con "Visa" que vencen el mismo día, **cuando** consulto el dashboard, **entonces** veo un solo pago con sus dos montos, sin sumarlos. Los pagos de "Visa" y "Diners" van separados, aunque venzan el mismo día.
5. **Dado** el caso del criterio 1, **cuando** pago una de las tres compras de "Visa", **entonces** su pago baja a 200 USD, y desaparece cuando las pago todas. **Cuando** confirmo el sueldo o descarto un gasto planificado, deja de aparecer. Si confirmo un gasto con una tarjeta, pasa a sumar en el pago de esa tarjeta.

## Notas

- **Un gasto planificado con tarjeta** aparece por su cuenta, en su fecha prevista. Solo entra en el pago de la tarjeta al confirmarlo.
- **La suma de los pagos puede ser menor que la deuda** de COI-25: aquella cuenta toda, y esta lista llega a 60 días.
- **No hay un máximo de elementos:** cuántos se ven a la vez lo decide la web.
- **Aquí se retiran** las transacciones recientes y la lista actual de cinco próximos pagos.
- **Fuera de alcance:**
  - pagar o confirmar desde el dashboard: se hace en las transacciones;
  - ver las compras que forman un pago: ya se puede filtrando las transacciones por método;
  - elegir otro horizonte que no sea 60 días;
  - avisos: "Reminders and notifications" en el roadmap.
- **Dependencias:** COI-26, por la fecha de la persona.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ver en el dashboard lo planificado y los pagos de crédito de los próximos 60 días, con lo atrasado primero |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería del Dashboard |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
