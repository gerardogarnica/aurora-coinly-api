# Reingeniería de categorías (Coinly 2.0) — Feature

**Fecha:** 2026-12-21
**Estado:** Implementado
**Milestone:** Reingeniería de Categorías
**Historias:** `docs/features/2026-001-category-redesign/COI-1-category-hierarchy.story.md`, `docs/features/2026-001-category-redesign/COI-2-category-archiving.story.md`, `docs/features/2026-001-category-redesign/COI-3-starter-catalog.story.md`, `docs/features/2026-001-category-redesign/COI-4-dashboard-category-breakdown.story.md`

## 1. Problema

Hoy las categorías son una lista plana, sin jerarquía, atada a 20 grupos fijos (`CategoryGroup`: Groceries, Housing, Vehicle…) que no reflejan cómo organiza su dinero cada persona. Además llevan atributos heredados que no aportan, como los días máximos para revertir un pago (`MaxDaysToReverse` en `src/Aurora.Coinly.Domain/Categories/Category.cs`). Con un uso real de más de 40 categorías, la lista termina desordenada y no se puede expresar un nivel de detalle dentro de un grupo amplio ("Transporte" con combustible, peajes y mantenimiento).

Este feature es el primer paso de **Coinly 2.0**, una versión abierta a cualquier persona que se construye desde cero, sin migrar los datos actuales. Para una versión así, la estructura de hoy no escala: cada persona necesita ordenar sus ingresos y gastos a su manera.

## 2. Usuarios afectados

Cualquier persona que empieza a llevar sus finanzas en Coinly 2.0 y quiere ordenar sus ingresos y gastos en categorías amplias con detalle dentro: quien registra sus gastos del día a día, quien arma su presupuesto a partir de ellos y quien lee el resumen del mes en el dashboard.

## 3. Valor esperado

- Una estructura clara de dos niveles (categoría y subcategoría) que cada persona adapta a su vida.
- Quien empieza no arranca en blanco: puede cargar un catálogo sugerido que luego cambia libremente.
- Un dashboard que resume el gasto del mes por esas categorías, en lugar de por grupos fijos que no eligió nadie.
- La base sobre la que el feature de presupuestos pondrá la clasificación de cada categoría (presupuesto fijo, variable, fondos para gastos ocasionales, fondo de emergencia, planificación futura), de modo que cada transacción, por su categoría, ya diga a qué parte del plan pertenece.

Se notaría en que una persona nueva ordena sus movimientos sin pelear con una lista impuesta, y en que el dashboard muestra el gasto con las mismas categorías que ella definió.

## 4. Alcance

**Dentro:**
- Categorías de ingreso y de gasto en exactamente dos niveles: categoría y subcategoría.
- Una transacción siempre se registra en una **subcategoría**, nunca en la categoría.
- La **categoría** lleva nombre, tipo (ingreso o gasto), icono, color y notas. La **subcategoría** lleva su nombre y hereda el tipo de su categoría; no tiene icono ni color.
- La persona crea, edita y archiva sus categorías y subcategorías, y puede mover una subcategoría de una categoría a otra.
- Archivar una categoría archiva también sus subcategorías. Lo archivado no se puede usar en transacciones nuevas, pero las transacciones que ya lo usan lo conservan como histórico.
- Desaparecen los grupos fijos y los días máximos para revertir.
- Un catálogo inicial sugerido, en español, que la persona carga a petición cuando aún no tiene categorías (el registro de cuentas nuevas lo ofrecerá cuando exista). La base es una clasificación real de 14 categorías y 66 subcategorías de gasto, generalizada para cualquier persona, más las de ingreso.
- Dashboard: el desglose del gasto del mes por categoría y subcategoría reemplaza al desglose por grupo fijo.

**Fuera de alcance:**
- Migrar las categorías y transacciones actuales: no se hará. Coinly 2.0 empieza de cero.
- Arrancar Coinly 2.0 con la base de datos vacía en producción: está decidido, pero se hace en el lanzamiento de 2.0, no en este feature.
- La clasificación de presupuesto de cada categoría, para ingresos y gastos (fijo, variable, fondos para gastos ocasionales, fondo de emergencia, planificación futura), y la evolución mensual del gasto recurrente en el dashboard: feature de presupuestos, el siguiente de la serie.
- Registro público y cuentas para cualquier persona: otro feature de la serie 2.0 (hoy no hay registro, a propósito).
- Catálogo inicial en otros idiomas: más adelante.
- Multimoneda en el dashboard (hoy suma en USD): punto del roadmap.
- El error de "deshacer pago", que no repone el saldo, el resumen mensual ni el presupuesto: queda para un feature posterior del rediseño.
- Sugerencias de categoría con IA: punto del roadmap.

## 5. Prioridad y tamaño

- **Prioridad:** Alta. Es el primer paso de Coinly 2.0 y el feature de presupuestos se construye sobre esta estructura.
- **Tamaño:** L (4 historias).

## 6. Historias candidatas

1. Organizar mis categorías de ingreso y gasto en categoría y subcategoría.
2. Archivar categorías y subcategorías que ya no uso sin perder el historial.
3. Cargar el catálogo sugerido de categorías.
4. Ver el gasto del mes por categoría y subcategoría en el dashboard.

## 7. Registro en Flowboard

**¿Milestone?** Sí: el feature es de tamaño L. Se crea en `Draft` y pasa a `Active` cuando empiece el trabajo.

| Campo | Valor |
|---|---|
| Nombre | Reingeniería de Categorías |
| Descripción | Primer paso de Coinly 2.0: categorías de ingreso y gasto en dos niveles (categoría con icono y color, y subcategoría), creadas y archivadas por cada persona, con un catálogo inicial sugerido en español y el dashboard desglosado por categoría. Quita los grupos fijos y los días para revertir. Base para el feature de presupuestos. |
| Color | — |
| Inicio objetivo | — |
| Fin objetivo | — |

## 8. Preguntas abiertas

Ninguna. Las dos que había quedaron resueltas en las historias:

- Una subcategoría solo se mueve a otra categoría del mismo tipo (COI-1, criterio 3).
- Las categorías y subcategorías archivadas se pueden reactivar, y una categoría reactivada recupera las subcategorías que se archivaron con ella (COI-2, criterio 4).
