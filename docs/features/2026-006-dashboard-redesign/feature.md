# Reingeniería del dashboard (Coinly 2.0) — Feature

**Fecha:** 2026-12-28
**Estado:** Implementado
**Milestone:** Reingeniería del Dashboard
**Historias:** `docs/features/2026-006-dashboard-redesign/COI-25-money-left.story.md`, `docs/features/2026-006-dashboard-redesign/COI-26-month-spending.story.md`, `docs/features/2026-006-dashboard-redesign/COI-27-upcoming.story.md`

## 1. Problema

El dashboard (`src/Aurora.Coinly.Application/Dashboard/`) no responde a lo primero que se pregunta quien abre Coinly: cuánto puede gastar. Además, sus cifras no son de fiar:

- El balance total y el gasto por categoría suman USD y EUR como si fueran lo mismo. Las tarjetas y la tendencia solo cuentan USD.
- El balance mezcla el dinero disponible con el ahorrado y no resta lo que se debe a crédito.
- El gasto del mes se cuenta con dos fechas: las tarjetas y la tendencia, al pagar; el desglose por categoría, al comprar. Con gastos a crédito, las cifras de un mismo mes no coinciden.
- A partir de la décima categoría, el gasto se agrupa en "Others" y no se puede ver qué hay dentro.
- Los próximos pagos son cinco transacciones sueltas. No dicen cuánto hay que pagar de cada tarjeta ni incluyen lo planificado.
- El mes cambia según la hora UTC. En Ecuador, desde las 19:00 del último día ya se muestra el mes siguiente.

Por eso el inicio nuevo de la web no lo usa: descarga un año de transacciones y calcula las cifras por su cuenta. Funciona, pero deja fuera las deudas de hace más de 365 días, y cualquier otro cliente tendría que repetir esos cálculos.

El resumen mensual (`src/Aurora.Coinly.Domain/Summary/MonthlySummary.cs`) solo alimenta las tarjetas y la tendencia, que el inicio nuevo no muestra. Guarda una suma que se puede obtener de las transacciones y se actualiza con unos segundos de retraso.

## 2. Usuarios afectados

Quien abre Coinly para saber cuánto puede gastar hoy, sobre todo si:

- paga con tarjeta de crédito y su saldo no refleja lo que ya debe;
- aparta dinero para ahorrar y no quiere contarlo como disponible;
- tiene dinero en más de una moneda.

## 3. Valor esperado

- Saber de un vistazo cuánto queda de verdad, en qué se fue el mes y qué hay que pagar pronto.
- Tener una sola regla para el gasto: cuenta en la fecha de compra, igual que en los presupuestos.

Se notaría en que las cifras del inicio coinciden con las de los wallets, las transacciones y los presupuestos, y en que la web deja de calcularlas.

## 4. Alcance

**Dentro:**

*Lo que queda*
- Por cada moneda: lo que hay en los wallets de uso diario, lo que se debe a crédito y la diferencia, que es lo que queda. Si es negativa, es lo que falta.
- Se resta **toda** la deuda a crédito pendiente, venza cuando venza y sin importar cuándo se compró.
- Lo planificado no resta, porque todavía no ha ocurrido.
- Lo ahorrado se muestra aparte y no cuenta como disponible.
- Los wallets activos, con su saldo, su tipo y, en los de ahorro, su propósito.

*El gasto del mes*
- Total y desglose por categoría, en cada moneda por separado.
- Un gasto cuenta en la **fecha de compra**, esté pagado o pendiente. Lo planificado y lo anulado no cuentan.
- Aparecen todas las categorías con gasto, sin agruparlas en "Others".

*Lo que viene*
- Junta, por fecha, los ingresos y gastos planificados y los pagos de crédito pendientes, hasta 60 días adelante. Lo atrasado también aparece, y va primero.
- Los pagos de crédito se agrupan por método de pago y fecha de vencimiento, con su total por moneda.

*Reglas comunes*
- El mes y el día de hoy son los de la persona, no los del servidor.
- Las monedas nunca se suman entre sí.

*Lo que se retira*
- Las tarjetas de ingresos y gastos con su variación, la tendencia de 12 meses, las transacciones recientes y el desglose por subcategoría.
- El resumen mensual guardado.

**Fuera de alcance:**
- Evolución mes a mes de ingresos, gastos y gasto recurrente, y cualquier gráfico: feature de informes, todavía sin carpeta. Contará el gasto por fecha de compra, como este.
- Plan del mes y ahorro del mes: no se llevan al dashboard, porque ya se consultan en el plan (COI-23 y COI-24).
- Consultar otros meses: no se hará aquí. Ya se puede en las transacciones y en el plan.
- Una vista con todos los movimientos juntos, incluidos transferencias y ajustes: otro feature.
- Elegir una moneda principal: después. Mientras tanto, la web usa la del primer wallet de uso diario.
- Convertir monedas: "Multi-currency" en el roadmap.
- Avisar de un pago próximo o vencido: "Reminders and notifications" en el roadmap.
- Migrar los resúmenes mensuales actuales: no se hará. Coinly 2.0 empieza de cero.

### Decisiones y reglas anteriores que cambian

Los documentos de los features anteriores son un registro histórico y no se editan; las historias de este feature recogen la regla nueva.

| Dónde | Regla actual | Regla nueva |
|---|---|---|
| Feature 2026-003, fuera de alcance | El dashboard solo sumará los wallets en USD hasta que exista multimoneda | Muestra cada moneda por separado, sin convertirlas |
| Feature 2026-003, fuera de alcance | Lo disponible menos lo que se debe a crédito queda para el dashboard ampliado del roadmap | Entra en este feature |
| Feature 2026-003, fuera de alcance | El dashboard mostrará el ahorro del mes | Se consulta en el plan del mes |
| COI-4, criterios 1 y 2 | El gasto se desglosa por subcategoría, y desde la décima categoría se suma en "Otras" | Se desglosa solo por categoría y aparecen todas |
| COI-7, criterio 4; COI-8, criterio 4; COI-13 y COI-14, criterio 2; COI-17, criterios 1 y 2 | Un movimiento cuenta en el resumen mensual al pagarse, unos segundos después | El resumen mensual desaparece. El gasto del mes cuenta al comprar y se ve al momento |
| COI-14, criterio 2 | Deshacer un pago descuenta el gasto del mes | El gasto sigue contando, porque la compra ocurrió, y vuelve a sumar en lo que se debe |
| COI-16, criterio 2 | Lo planificado no aparece en el dashboard | Aparece en lo que viene. Sigue sin cambiar saldos ni gastos |
| COI-18, criterio 2 | Las transacciones recientes no incluyen las anuladas | El dashboard ya no muestra transacciones recientes |

## 5. Prioridad y tamaño

- **Prioridad:** Media. La web ya muestra el inicio nuevo, pero con cifras que calcula por su cuenta. Es el siguiente paso de Coinly 2.0, y los cinco anteriores le prepararon la base.
- **Tamaño:** M (3 historias).

## 6. Historias candidatas

1. Ver cuánto me queda de verdad en cada moneda.
2. Ver en qué se fue mi dinero este mes.
3. Ver lo que viene: planificados y pagos de crédito.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño M. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería del Dashboard |
| Descripción | Sexto paso de Coinly 2.0: el inicio muestra, por moneda, cuánto queda después de restar lo que se debe a crédito, y aparte lo ahorrado. El gasto del mes se desglosa por categoría y cuenta en la fecha de compra. Lo que viene junta lo planificado y los pagos de crédito de los próximos 60 días. Se retiran las tarjetas con variación, la tendencia, las transacciones recientes y el resumen mensual guardado. |
| Color | Amber |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

- El resumen mensual es lo único que hoy se actualiza en segundo plano a partir de los pagos. Al retirarlo, ese mecanismo se queda sin uso: el spec decide si se conserva para lo que venga (recordatorios, por ejemplo) o se retira también.
