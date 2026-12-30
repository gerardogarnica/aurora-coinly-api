# Ver cuánto me queda de verdad en cada moneda — Historia

**Fecha:** 2026-12-29
**Estado:** Implementado
**Tickets:** COI-25
**Feature:** `docs/features/2026-006-dashboard-redesign/feature.md`
**Spec:** `docs/features/2026-006-dashboard-redesign/dashboard-redesign.design.md`

## Historia

**Como** persona que paga con crédito y aparta dinero para ahorrar, **quiero** ver al abrir Coinly cuánto me queda después de restar lo que debo, **para** saber cuánto puedo gastar sin contar con dinero que ya está comprometido.

## Criterios de aceptación

1. **Dado** que tengo 800 USD en "Banco" y 50 en "Efectivo", de uso diario, 1000 en "Emergencias", de ahorro, y gastos pendientes de 300 USD con "Visa", 120 con "Diners" y 80 con "American", **cuando** consulto el dashboard, **entonces** veo que tengo 850 USD, debo 500 y me quedan 350. También veo cuánto debo con cada tarjeta, de mayor a menor. Los 1000 ahorrados aparecen aparte.
2. **Dado** que debo a crédito más de lo que tengo, **cuando** consulto el dashboard, **entonces** lo que me queda es negativo e indica cuánto me falta. Cuenta toda la deuda pendiente: la vencida, la que vence dentro de meses, la de compras de hace más de un año y la de un método archivado.
3. **Dado** el caso del criterio 1, **cuando** pago los 300 USD de "Visa" desde "Banco", **entonces** tengo 550, debo 200 y me siguen quedando 350. **Cuando** anulo un gasto pendiente, deja de contar en lo que debo. **Cuando** planifico un gasto o un ingreso, no cambia ninguna de estas cifras.
4. **Dado** que tengo 850 USD y una deuda de 40 EUR, sin ningún wallet en euros, **cuando** consulto el dashboard, **entonces** veo cada moneda por separado, sin convertirlas ni sumarlas: en euros tengo 0 y me faltan 40. Una moneda en la que solo tengo ahorros también aparece.
5. **Dado** que tengo wallets de los dos tipos y uno archivado, **cuando** consulto el dashboard, **entonces** veo los activos con su nombre, icono, color, saldo y tipo, y el propósito en los de ahorro. El archivado no aparece. Si aún no tengo wallets ni deudas, recibo una respuesta sin monedas ni wallets, y no un error.

## Notas

- **Sustituye al balance total,** que sumaba monedas distintas e incluía lo ahorrado.
- **Una tarjeta con gastos en dos monedas** aparece en cada una con su monto.
- **Un wallet de uso diario en negativo resta** de lo que tengo.
- **Las cifras cambian al momento,** sin los segundos de espera del resumen mensual.
- **No hay criterio de error:** la consulta no recibe el id de ningún recurso, y cada persona solo ve lo suyo.
- **La web solo nombra hoy la tarjeta cuando la deuda es de una;** si es de varias, dice "a crédito". Mostrar el desglose es un cambio de diseño de la web y no forma parte de esta historia.
- **Fuera de alcance:**
  - el gasto del mes, y la retirada de las tarjetas con variación, la tendencia y el resumen mensual (historia 2);
  - cuándo vence cada pago, lo planificado, y la retirada de las transacciones recientes (historia 3);
  - elegir una moneda principal y convertir monedas (ver el alcance del feature).
- **Dependencias:** ninguna.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Ver en el dashboard cuánto queda por moneda, después de restar la deuda a crédito |
| Tipo | `Story` |
| Prioridad | `Medium` |
| Puntos estimados | — |
| Milestone | Reingeniería del Dashboard |
| Componente | Internal API |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
