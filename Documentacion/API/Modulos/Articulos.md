# Artículos y stock

El catálogo de artículos con sus códigos de barras, y el stock general por sucursal: cada movimiento queda en el
kardex y actualiza el stock en la misma transacción.

## Conceptos

| Concepto | Qué es |
|---|---|
| Artículo | Raíz del agregado. `Codigo` único, tipo, unidad de medida, alícuota de IVA, `ControlaStock`, `Activo` y `rowVersion` |
| Tratamiento de IVA | `G` gravado, `E` exento, `N` no gravado. Exento no es lo mismo que gravado al 0 %: ARCA los pide por separado |
| Tipo de artículo | `P` Producto, `M` Materia prima, `I` Insumo, `S` Servicio |
| Código del artículo | Barras, QR o interno (`EsInterno`). Identifica a **un solo** artículo: el lector busca por ese valor |
| Stock | Cantidad por **sucursal y artículo** (`ArticuloStock`), en la unidad base del artículo |
| Kardex | Historial de solo inserción (`ArticuloKardex`): cada línea apunta al `Documento` que la originó |
| Movimiento de stock | Un documento que mueve mercadería: ajuste (`AJI`, `AJE`, `MER`) o transferencia (`TRS` + `TRE`) |

### Tipos de movimiento

| Tipo | Nombre | Impacto | Grupo | Cómo se carga |
|---|---|---|---|---|
| `AJI` | Ajuste de ingreso | Suma | `AJUSTES_STOCK` | A mano |
| `AJE` | Ajuste de egreso | Resta | `AJUSTES_STOCK` | A mano |
| `MER` | Merma | Resta | `AJUSTES_STOCK` | A mano |
| `TRS` | Transferencia salida | Resta | `TRANSFERENCIAS_STOCK` | Lo emite la transferencia |
| `TRE` | Transferencia entrada | Suma | `TRANSFERENCIAS_STOCK` | Lo emite la transferencia |

A mano solo se cargan los del grupo `AJUSTES_STOCK`: una venta o una transferencia salen de su propio documento. Es un
**catálogo de sistema**: se cambia solo por script, nunca por la API.

## Reglas

| Regla | Error |
|---|---|
| Código de artículo único | `ART_CODIGO_DUPLICADO` |
| Un código de barras pertenece a un solo artículo | `ART_CODIGO_BARRAS_DUPLICADO` |
| Un código no se carga dos veces en el mismo request | `ART_CODIGO_BARRAS_REPETIDO` |
| Un servicio no controla stock | `ART_SERVICIO_CONTROLA_STOCK` |
| Exento y no gravado llevan la alícuota de 0 % | `ART_SIN_IVA_CON_ALICUOTA` |
| Sin `tratamientoIVA`, el alta lo deja gravado y la modificación conserva el que tenía | — |
| No se cambia la unidad de un artículo con movimientos (cambiaría el sentido de lo registrado) | `ART_UNIDAD_CON_MOVIMIENTOS` |
| No deja de controlar stock mientras tenga stock | `ART_CONTROL_STOCK_CON_STOCK` |
| No se da de baja con stock en alguna sucursal | `ART_CON_STOCK` |
| **El stock nunca queda negativo** | `ART_STOCK_INSUFICIENTE` (dice qué artículo) |
| No se vende ni se mueve stock de un artículo inactivo o que no controla stock | `ART_ARTICULO_INACTIVO`, `ART_NO_CONTROLA_STOCK` |
| Un movimiento tiene al menos una línea y una sola por artículo | `ART_MOVIMIENTO_SIN_LINEAS`, `ART_ARTICULO_REPETIDO` |
| Cantidades siempre positivas: si suma o resta lo dice el tipo | 400 `GEN_SOLICITUD_INVALIDA` |
| Origen y destino de una transferencia son distintos | `ART_TRANSFERENCIA_MISMA_SUCURSAL` |

## Cómo se mueve el stock

Todo lo que mueve mercadería pasa por **`RegistradorStock`**, dentro de la transacción de quien lo llama:

1. Escribe la línea de kardex.
2. Actualiza `ArticuloStock` con un `UPDATE` atómico: si suma y no hay fila, la crea; si resta, solo si alcanza.
3. Si no alcanza, el caso de uso responde `ART_STOCK_INSUFICIENTE` y se deshace todo, incluido el número del documento.

Las reglas de cada origen (qué artículos se pueden mover) las valida el caso de uso que llama, no el registrador.

### Ajuste

`POST MIGASOFT/movimientos-stock` con un tipo de `GET MIGASOFT/movimientos-stock/tipos-ajuste`, la sucursal y las
líneas. La API pone el número (serie de la sucursal) y la fecha (hoy, en la zona configurada).

### Transferencia

`POST MIGASOFT/transferencias-stock` en **una sola transacción**: emite el `TRS` en el origen y el `TRE` en el destino
(cada uno con la serie de su sucursal, y el `TRE` apuntando al `TRS`), y mueve el stock. Es inmediata: no hay
mercadería en tránsito.

> **Orden de bloqueo.** Toda operación que mueve stock de varias sucursales lo hace en orden de `SucursalId` (y dentro de
> cada una, de `ArticuloId`), nunca de origen a destino. Si no, una transferencia 1→2 y una 2→1 simultáneas se esperan
> entre sí y SQL Server mata una (deadlock → 500). Lo prueba `ConcurrenciaStockTests`.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/articulos/{id}` | `ARTICULOS_VER` | Artículo con sus códigos |
| `GET MIGASOFT/articulos/buscar?q=&limite=` | `ARTICULOS_VER` | Busca (activos o no) por código, descripción o código de barras exacto |
| `POST MIGASOFT/articulos` | `ARTICULOS_ALTA` | Alta con códigos |
| `PUT MIGASOFT/articulos/{id}` | `ARTICULOS_MODIFICAR` | Modificación con estado final de los códigos |
| `DELETE MIGASOFT/articulos/{id}?rowVersion=` | `ARTICULOS_BAJA` | Baja lógica (sin stock) |
| `GET MIGASOFT/articulos/stock?sucursalId=&articuloId=&pagina=&tamanio=` | `STOCK_VER` | Stock por sucursal y artículo, paginado |
| `GET MIGASOFT/articulos/kardex?articuloId=&sucursalId=&desde=&hasta=&tipoComprobanteId=&pagina=&tamanio=` | `STOCK_VER` | Kardex general, del más nuevo al más viejo, paginado |
| `GET MIGASOFT/movimientos-stock/tipos-ajuste` | Token | Tipos de ajuste cargables a mano |
| `GET MIGASOFT/movimientos-stock/{id}` | `STOCK_VER` | Un movimiento con sus líneas |
| `POST MIGASOFT/movimientos-stock` | `STOCK_AJUSTAR` | Ajuste de stock |
| `POST MIGASOFT/transferencias-stock` | `STOCK_TRANSFERIR` | Transferencia entre sucursales |
| `GET MIGASOFT/tipos-articulo` | Token | Tipos de artículo vigentes |
| `GET MIGASOFT/unidades-medida` | Token | Unidades de medida vigentes |
