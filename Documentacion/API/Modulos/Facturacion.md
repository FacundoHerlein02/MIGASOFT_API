# Facturación

Con qué condición se vende, con qué se cobra y en cuántas cuotas. Hoy tiene los catálogos que va a usar la factura:
condiciones de venta, medios de pago, marcas de tarjeta y planes de financiación. **Todavía no emite comprobantes.**

## Conceptos

| Concepto | Qué es |
|---|---|
| Condición de venta | Qué tipo de venta es y qué descuento lleva sobre el precio de lista. Son tres fijas |
| Medio de pago | Con qué se paga: efectivo, cheque, transferencia, tarjeta de crédito o de débito |
| Marca de tarjeta | Visa, Mastercard… Agrupa los planes que ofrece esa tarjeta |
| Plan propio | Cuotas de la empresa, para cuenta corriente. No tiene `marcaTarjetaId` |
| Plan de tarjeta | Cuotas que ofrece una tarjeta. Su interés no tiene relación con el de los planes propios |
| `coeficiente` | Por cuánto se multiplica el importe financiado: `1` = sin interés, `1.15` = 15 % más |

### Las tres condiciones

| `codigo` | Cuándo se usa | Precio |
|---|---|---|
| `CONTADO` | Todo en un pago: efectivo, transferencia, débito o crédito en un pago | De lista, menos el descuento de la condición |
| `TARJETA` | Cuotas con tarjeta, solas o combinadas con un pago | De lista. El interés del plan, solo sobre la parte en cuotas |
| `CUENTA_CORRIENTE` | Cuotas propias. Es la única con `requiereCuentaCorriente` | De lista, más el interés del plan propio |

Cómo se calcula cada precio lo va a aplicar la emisión de la factura: hoy la API solo guarda los porcentajes y los planes.

Las cuotas de todo plan son mensuales, y la primera vence al mes de la compra.

## Reglas

Las condiciones de venta y los medios de pago son [catálogos de sistema](Catalogos.md#conceptos): se cargan por script. La
única excepción es el descuento de la condición, que cambia seguido y se edita desde la API.

### Condiciones de venta

| Regla | Error |
|---|---|
| Solo se modifica `descuentoPorcentaje`. No hay alta ni baja | — |
| El descuento es obligatorio, desde 0 y menor a 100, con hasta 2 decimales | `GEN_SOLICITUD_INVALIDA` |

El descuento es el mismo para todos los artículos y clientes. Los tres arrancan en 0.

### Marcas de tarjeta

| Regla | Error |
|---|---|
| La descripción no se repite entre las vigentes, sin distinguir mayúsculas | `FAC_MARCA_TARJETA_EN_USO` |
| No se da de baja con planes vigentes, aunque estén inactivos | `FAC_MARCA_TARJETA_CON_PLANES` |
| Inactiva, no se ofrece y sus planes tampoco. Al reactivarla vuelven solos | — |

### Planes de financiación

| Regla | Error |
|---|---|
| La descripción no se repite entre los vigentes, sin distinguir mayúsculas | `FAC_PLAN_DESCRIPCION_EN_USO` |
| Propio hay **uno solo por cantidad de cuotas**, contando los inactivos: el cliente elige las cuotas y de ahí sale el interés | `FAC_PLAN_CUOTAS_EN_USO` |
| De una tarjeta puede haber varios con las mismas cuotas | — |
| La tarjeta existe y está activa | `FAC_REFERENCIA_INEXISTENTE` |
| De 1 a 60 cuotas | `GEN_SOLICITUD_INVALIDA` |
| El coeficiente es obligatorio, de 1 a 10, con hasta 6 decimales. El tope frena un error de tipeo: `15` en lugar de `1.15` | `GEN_SOLICITUD_INVALIDA` |
| Después del alta solo cambian la descripción y si está activo. Si el `PUT` trae otro campo, se ignora | — |

La tarjeta, las cuotas y el interés no cambian porque las ventas hechas apuntan al plan.

Las condiciones, las marcas y los planes usan `rowVersion` (ver
[Concurrencia](../03_Convenciones.md#concurrencia-optimista-rowversion)).

## Cómo se cambia el interés de un plan propio

1. Dar de baja el plan (`DELETE`). Las ventas que lo usaron lo conservan.
2. Dar de alta otro con las mismas cuotas y el coeficiente nuevo.

Desactivarlo no alcanza: sigue ocupando esa cantidad de cuotas.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/condiciones-venta` | Token | Condiciones activas, por descripción |
| `GET MIGASOFT/condiciones-venta/{id}` | Token | Una condición |
| `PUT MIGASOFT/condiciones-venta/{id}` | `FINANCIACION_MODIFICAR` | Cambia el descuento |
| `GET MIGASOFT/medios-pago` | Token | Medios de pago activos, por descripción |
| `GET MIGASOFT/marcas-tarjeta?incluirInactivas=` | Token | Marcas activas, por descripción; con `true`, también las inactivas |
| `GET MIGASOFT/marcas-tarjeta/{id}` | Token | Una marca, activa o no |
| `POST MIGASOFT/marcas-tarjeta` | `FINANCIACION_ALTA` | Alta |
| `PUT MIGASOFT/marcas-tarjeta/{id}` | `FINANCIACION_MODIFICAR` | Modifica la descripción y si está activa |
| `DELETE MIGASOFT/marcas-tarjeta/{id}?rowVersion=` | `FINANCIACION_BAJA` | Baja lógica |
| `GET MIGASOFT/planes-financiacion?incluirInactivos=` | Token | Planes que se pueden usar: primero los propios y después los de cada tarjeta, por cuotas. Con `true`, también los inactivos y los de tarjetas inactivas |
| `GET MIGASOFT/planes-financiacion/{id}` | Token | Un plan, activo o no |
| `POST MIGASOFT/planes-financiacion` | `FINANCIACION_ALTA` | Alta. Sin `marcaTarjetaId` es un plan propio |
| `PUT MIGASOFT/planes-financiacion/{id}` | `FINANCIACION_MODIFICAR` | Modifica la descripción y si está activo |
| `DELETE MIGASOFT/planes-financiacion/{id}?rowVersion=` | `FINANCIACION_BAJA` | Baja lógica |
