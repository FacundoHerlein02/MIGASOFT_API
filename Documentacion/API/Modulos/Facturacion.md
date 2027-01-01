# Facturación

Emite las facturas de contado, con tarjeta y a cuenta corriente, las consulta con todos sus impuestos y mantiene los catálogos que definen cómo
se cobra: condiciones de venta, medios de pago, marcas de tarjeta y planes de financiación.

> **Límites de hoy**: no hay cheques ni notas de crédito; solo se factura en pesos, y no se pide el CAE. Hasta
> tener el CAE y el punto de venta de ARCA, lo que se emite no sirve como factura real.

## Conceptos

| Concepto | Qué es |
|---|---|
| Comprobante | Factura o nota de un cliente: cabecera, renglones, pagos y tributos. Una vez emitido no se modifica ni se borra |
| Tipo de renglón | `A` artículo, `I` interés, `C` otro concepto (todavía nadie lo emite). Solo el artículo lleva `articuloId` |
| `claveEmision` | Un GUID que genera quien vende, uno por venta. Repetir el pedido no emite dos facturas |
| Tratamiento de IVA | `G` gravado, `E` exento, `N` no gravado. Sale del [artículo](Articulos.md#conceptos) y queda congelado en el renglón |
| Condición de venta | Qué tipo de venta es y qué descuento lleva sobre el precio de lista. Son tres fijas |
| Medio de pago | Con qué se paga: efectivo, cheque, transferencia, tarjeta de crédito o de débito |
| Marca de tarjeta | Visa, Mastercard… Agrupa los planes que ofrece esa tarjeta |
| Plan propio | Cuotas de la empresa, para [cuenta corriente](CuentasCorrientes.md). No tiene `marcaTarjetaId` |
| Plan de tarjeta | Cuotas que ofrece una tarjeta. Su interés no tiene relación con el de los planes propios |
| `coeficiente` | Por cuánto se multiplica el importe financiado: `1` = sin interés, `1.15` = 15 % más |

### Las tres condiciones

| `codigo` | Cuándo se usa | Precio |
|---|---|---|
| `CONTADO` | Todo en un pago: efectivo, transferencia, débito o crédito en un pago | De lista, menos el descuento de la condición |
| `TARJETA` | Cuotas con tarjeta, solas o combinadas con un pago | De lista. El interés del plan, solo sobre la parte en cuotas |
| `CUENTA_CORRIENTE` | Cuotas propias. Es la única con `requiereCuentaCorriente` | De lista, más el interés del plan propio |

Las cuotas de todo plan son mensuales, y la primera vence al mes de la compra.

## Reglas

### Facturas

| Regla | Error |
|---|---|
| Letra A a responsables inscriptos y monotributistas; B a consumidores finales y exentos | — |
| El precio sale de las [listas del cliente](ListasPrecio.md). Sin precio en ninguna, el artículo no se vende | `LPR_*` |
| Cambiar el precio o dar un descuento pide `COMPROBANTES_CAMBIAR_PRECIO`. El descuento de la condición es automático y no lo pide | 403 `FAC_CAMBIO_PRECIO_SIN_PERMISO` |
| Los pagos, más lo financiado en cuenta corriente, suman el total justo, con IVA y sin el interés. El error dice los dos importes | `FAC_PAGOS_NO_COINCIDEN` |
| Contado es sin cuotas ni interés | `FAC_CONTADO_FINANCIADO` |
| Tarjeta lleva al menos un pago con tarjeta de crédito y su plan | `FAC_TARJETA_SIN_PLAN` |
| Con tarjeta se indica la marca, y el plan es de esa marca. El débito no lleva plan | `FAC_PAGO_SIN_MARCA`, `FAC_PLAN_DE_OTRA_MARCA`, `FAC_DEBITO_CON_PLAN` |
| Un medio que no es tarjeta no lleva marca ni plan | `FAC_PAGO_NO_ES_TARJETA` |
| Transferencia y tarjetas llevan número de referencia | `FAC_PAGO_SIN_REFERENCIA` |
| El cheque todavía no se acepta | `FAC_CHEQUE_NO_DISPONIBLE` |
| Cliente y artículos activos | `FAC_CLIENTE_INACTIVO`, `ART_ARTICULO_INACTIVO` |
| Alcanza el stock de la sucursal. Un servicio no mueve stock | `ART_STOCK_INSUFICIENTE` |
| La sucursal tiene un punto de venta activo | `DOC_SUCURSAL_SIN_PUNTO_VENTA`, `DOC_PUNTO_VENTA_INACTIVO` |
| Una `claveEmision` ya usada en otra venta se rechaza | 409 `FAC_CLAVE_EMISION_EN_USO` |
| Hasta 200 artículos y 20 pagos por venta | `GEN_SOLICITUD_INVALIDA` |

Todo o nada: si algo falla, no queda nada guardado y el número no se pierde.

### Venta a cuenta corriente

| Regla | Error |
|---|---|
| La condición `CUENTA_CORRIENTE` lleva el objeto `cuentaCorriente`, y las otras no | `FAC_CUENTA_CORRIENTE_REQUERIDA`, `FAC_CUENTA_CORRIENTE_NO_CORRESPONDE` |
| Hay un plan propio activo con esas cuotas: de ahí sale el interés | `FAC_PLAN_PROPIO_INEXISTENTE` |
| Cada cuota es de al menos un centavo | `CCT_CUOTAS_EXCESIVAS` |
| La cuenta existe, está activa y es de la misma moneda que la venta | `CCT_REFERENCIA_INEXISTENTE`, `CCT_CUENTA_INACTIVA`, `CCT_CUENTA_DE_OTRA_MONEDA` |
| Compra el titular o un autorizado vigente y sin suspender | `CCT_COMPRADOR_NO_AUTORIZADO` |
| La deuda de **toda** la cuenta más esta compra, con su interés, no pasa el límite de crédito. Sin límite cargado no se controla | `CCT_LIMITE_SUPERADO` |
| El consumidor final no compra a cuenta corriente | `CCT_CONSUMIDOR_FINAL` |

### Condiciones de venta y medios de pago

Las condiciones de venta y los medios de pago son [catálogos de sistema](Catalogos.md#conceptos): se cargan por script. La
única excepción es el descuento de la condición, que cambia seguido y se edita desde la API.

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

## Cómo se emite una factura

`POST MIGASOFT/facturas`. Quien vende carga la sucursal, el cliente, los artículos, la condición y los pagos; la letra, el número,
la fecha (hoy), los precios y el IVA los pone la API. La letra sale de la categoría de IVA del cliente (`letraFactura` en
[categorías de IVA](Catalogos.md#categorías-de-iva)). La factura guarda esa categoría y la muestra en `receptor.categoriaIVA`: no cambia
aunque después cambie la del cliente.

```json
{
  "claveEmision": "7f0c1c5e-0f5b-4a57-9d6b-3c1f6a0e2b11",
  "sucursalId": 1,
  "clienteId": 1,
  "condicionVentaId": 3,
  "lineas": [ { "articuloId": 1, "cantidad": 1 } ],
  "pagos": [
    { "tipoMedioPagoId": 1, "importe": 2100 },
    { "tipoMedioPagoId": 4, "importe": 10000, "marcaTarjetaId": 1, "planFinanciacionId": 2, "numeroReferencia": "0001" }
  ]
}
```

**El importe de cada pago va sin el interés**: es la parte de la venta que cubre. El interés lo agrega la API. Con un artículo de
$10.000 sin IVA:

| | Contado, con 15 % de descuento | Tarjeta: $2.100 en efectivo y $10.000 en 3 cuotas (15 %) |
|---|---|---|
| Neto de los artículos | 10.000 − 1.500 = 8.500 | 10.000 |
| IVA 21 % | 1.785 | 2.100 |
| **Los pagos suman** | **10.285** | **12.100** |
| Interés, con su IVA | — | 1.500 |
| **Total de la factura** | **10.285** | **13.600** |

- El IVA se calcula sobre el total de cada alícuota y los centavos se reparten entre los renglones: 10 renglones de $10,02 dan
  $21,04 de IVA, no $21,00.
- El interés va en un renglón aparte (`tipo` `I`), uno por alícuota si la venta mezcla varias.

### Con una parte a cuenta corriente

Lo que se financia va en `cuentaCorriente`, sin el interés. Los `pagos` son el anticipo: pueden venir vacíos, o combinar medios como en
cualquier venta. La cuenta se manda siempre, aunque el cliente tenga una sola.

```json
{
  "claveEmision": "0b8f6a52-6a0e-4a43-8d1a-5f6f0a3c9d77",
  "sucursalId": 1,
  "clienteId": 1,
  "condicionVentaId": 2,
  "lineas": [ { "articuloId": 1, "cantidad": 10 } ],
  "pagos": [ { "tipoMedioPagoId": 1, "importe": 21000 } ],
  "cuentaCorriente": { "cuentaCorrienteId": 1, "importe": 100000, "cantidadCuotas": 3 }
}
```

Una venta de $121.000, con $21.000 de anticipo y el resto en 3 cuotas al 10 %:

| | Importe |
|---|---|
| Artículos, con IVA | 121.000 |
| Interés, con su IVA | 10.000 |
| **Total de la factura** | **131.000** |
| Anticipo | 21.000 |
| **Deuda en la cuenta** | **110.000** |
| Cuotas | 36.666,66 + 36.666,66 + 36.666,68 |

- Cada cuota vence el mismo día que la venta, en los meses siguientes. Si el mes es más corto, el último día: una venta del 31 de enero
  vence el 28 de febrero y el 31 de marzo.
- Los centavos que sobran van en la última cuota.
- La factura devuelve la cuenta, su titular, el plan y las cuotas en `cuentaCorriente`. En las demás ventas es `null`.
- Las ventas de una misma cuenta se emiten de a una: dos a la vez no pasan el límite entre las dos.

### Si no llegó la respuesta

Repetir el pedido **con la misma `claveEmision`**: devuelve la factura ya emitida, aunque mientras tanto haya cambiado un precio o
se haya terminado el stock. Una clave nueva emite otra factura.

Tiene que ser el pedido **tal cual**. Si se corrige algo (el cliente, el comprador, un artículo, un precio cargado a mano, un pago o lo financiado) y
se reenvía con la misma clave, se rechaza con `FAC_CLAVE_EMISION_EN_USO`: la primera factura puede haberse emitido. Antes de
generar una clave nueva, buscarla en `GET MIGASOFT/comprobantes`. Las observaciones no se comparan.

### Venta a consumidor final

Sin `clienteId`, la venta va al [cliente consumidor final](Clientes.md#el-cliente-consumidor-final) que tiene asignado la sucursal. La
factura sale sin identificar a quien compra (`docTipo` 99). Con `receptor` (nombre y DNI) sale a su nombre, sin crear un cliente.

| Regla | Error |
|---|---|
| Si la sucursal no tiene uno asignado, toda venta lleva `clienteId` | `FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL` |
| No se vende con el consumidor final de otra sucursal: mezclaría las ventas de las dos | `FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE` |
| Desde $10.000.000, inclusive, `receptor` es obligatorio. El importe está en `Facturacion:ImporteReceptorObligatorio` | `FAC_RECEPTOR_REQUERIDO` |
| En una venta a otro cliente no se manda `receptor`: ya tiene su CUIT | `FAC_RECEPTOR_NO_CORRESPONDE` |

## Cómo se leen los impuestos

`GET MIGASOFT/comprobantes/{id}` los devuelve ya sumados:

```json
{
  "netoGravado": 8500, "noGravado": 0, "exento": 0,
  "iva": { "total": 1785, "detalle": [ { "alicuota": 21, "base": 8500, "importe": 1785 } ] },
  "tributos": { "total": 0, "detalle": [] },
  "total": 10285
}
```

`total` es la suma de los cinco importes. En `tributos.detalle` va cada tipo con su total y sus `jurisdicciones`: provincia, base,
alícuota e importe. Hoy viene siempre vacío: la API todavía no calcula percepciones.

## Cómo se cambia el interés de un plan propio

1. Dar de baja el plan (`DELETE`). Las ventas que lo usaron lo conservan.
2. Dar de alta otro con las mismas cuotas y el coeficiente nuevo.

Desactivarlo no alcanza: sigue ocupando esa cantidad de cuotas.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `POST MIGASOFT/facturas` | `COMPROBANTES_EMITIR` | Emite una factura, descuenta el stock y, a cuenta corriente, carga la deuda |
| `GET MIGASOFT/comprobantes/{id}` | `COMPROBANTES_VER` | Un comprobante con renglones, pagos, cuotas e impuestos |
| `GET MIGASOFT/comprobantes?desde=&hasta=&clienteId=&tipo=&numero=&pagina=&tamanio=` | `COMPROBANTES_VER` | Comprobantes con sus totales, del más nuevo al más viejo. `tipo` es el código: `FACTA`, `FACTB` |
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
