# Definir mis métodos de pago de contado y de crédito — Historia

**Fecha:** 2026-12-23
**Estado:** Implementado
**Tickets:** COI-5
**Feature:** `docs/features/2026-002-payment-method-redesign/feature.md`
**Spec:** `docs/features/2026-002-payment-method-redesign/payment-method-redesign.design.md`

## Historia

**Como** persona que paga unas cosas al momento y otras a crédito, **quiero** definir cada método de pago como de contado o de crédito, **para** que Coinly sepa cuáles sacan el dinero de un wallet al momento y cuáles dejan una deuda por pagar.

## Criterios de aceptación

1. **Dado** que tengo el wallet "Banco", **cuando** creo el método de contado "Débito" con ese wallet, **entonces** lo veo en mi lista como de contado y con su wallet. Si no indico wallet, está eliminado, o envío día de corte o de pago, recibo un 400.
2. **Dado** que tengo una tarjeta que corta el 20 y se paga el 5, **cuando** creo el método de crédito "Visa" con esos días, **entonces** lo veo como de crédito, con sus dos días y sin wallet. Si falta un día, no está entre 1 y 31, o envío un wallet, recibo un 400.
3. **Dado** que ya tengo "Débito" y "Visa", **cuando** los edito, **entonces** puedo cambiar el nombre y las notas de ambos, el wallet de "Débito" y los días de "Visa", con las mismas reglas que al crearlos. El tipo no se puede cambiar.
4. **Dado** que "Débito" está activo y usa "Banco", **cuando** intento eliminar "Banco", **entonces** recibo un 400 y el wallet sigue activo. Si antes asigno otro wallet a "Débito" y ningún otro método activo usa "Banco", puedo eliminarlo.
5. **Dado** que otra persona tiene sus propios wallets y métodos de pago, **cuando** intento usar uno de sus wallets en mi método, o ver o editar uno de sus métodos, **entonces** recibo un 404, igual que si no existiera.

## Notas

- Desaparecen la recurrencia, el marcado automático como pagado y los días para revertir: ni se piden ni se muestran. Deshacer un pago deja de tener límite de días.
- El método por defecto funciona como hoy: el primero que se crea lo es, y puede ser de cualquiera de los dos tipos.
- Editar un método no cambia los gastos ya registrados: conservan su fecha máxima de pago y el wallet con el que se pagaron.
- El criterio 4 incluye corregir un probable error actual, visto al leer el código y sin probar: la regla que impide eliminar un wallet con métodos activos existe, pero no llegaría a aplicarse.
- Fuera de alcance: archivar y reactivar métodos (historia 2 del feature), y que el tipo decida si un gasto nace pagado o pendiente (historias 3 y 4). Hasta entonces, el pago se sigue indicando al registrar el gasto.
- Dependencias: ninguna. Las otras tres historias del feature dependen de esta.

## Registro en Flowboard

| Campo | Valor |
|---|---|
| Título | Definir métodos de pago de contado (con wallet) y de crédito (con días de corte y de pago) |
| Tipo | `Story` |
| Prioridad | `High` |
| Puntos estimados | — |
| Milestone | Reingeniería de Métodos de Pago |
| Componente | — |

**Descripción** (≤ 4000 caracteres): la historia y los criterios de aceptación tal como están arriba.
