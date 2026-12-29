# Listas de precio

Las listas de precio, los precios de cada artículo y qué listas puede usar cada cliente. Responde una pregunta: **qué
precio paga este cliente por este artículo**. La facturación, cuando exista, va a usar la misma respuesta.

## Conceptos

| Concepto | Qué es |
|---|---|
| Lista | Un conjunto de precios en **una moneda**. Tiene `rowVersion` |
| Precio | De un artículo en una lista, **sin IVA** y por unidad base. Tiene su propia `rowVersion` (`detalleId` es su id) |
| Lista predeterminada | La general de su moneda. Da el precio al cliente sin lista y al artículo que no está en la lista elegida |
| Listas del cliente | Las que puede usar. Pueden ser varias, y de monedas distintas |

## Qué precio paga un cliente

`GET MIGASOFT/clientes/{clienteId}/precios?articuloId=10&articuloId=12&monedaId=1` sigue estos pasos:

1. Toma las listas del cliente que están **activas y en esa moneda**.
2. Elige una:

   | Listas en esa moneda | `listaPrecioId` | Resultado |
   |---|---|---|
   | Ninguna | No va | Solo la predeterminada |
   | Una | Opcional | Esa |
   | Varias | **Obligatorio** | La elegida. Sin elegir: `LPR_LISTA_REQUERIDA` |

3. Busca cada artículo en esa lista y, si no está, en la predeterminada de la moneda.
4. Si algún artículo no está en ninguna, no se vende: responde `LPR_ARTICULO_SIN_PRECIO` por cada uno.

```json
{ "articuloId": 10, "precio": 1500.50, "listaPrecioId": 3, "esPredeterminada": false }
```

Un precio **0 es un precio**: no se busca en la predeterminada.

## Reglas

### Listas

| Regla | Error |
|---|---|
| El código no se repite entre las vigentes | `LPR_LISTA_CODIGO_EN_USO` |
| La moneda existe y está activa. No cambia después del alta: los precios cargados pasarían a valer otra cosa | `LPR_REFERENCIA_INEXISTENTE` |
| Hay una sola predeterminada por moneda. Marcar otra le saca la marca a la anterior, en la misma transacción | `LPR_PREDETERMINADA_EN_USO` si dos usuarios marcan a la vez |
| La predeterminada no se desactiva ni se da de baja: antes hay que marcar otra o sacarle la marca | `LPR_PREDETERMINADA_INACTIVA`, `LPR_PREDETERMINADA_CON_BAJA` |
| No se da de baja una lista que tiene un cliente vigente | `LPR_LISTA_CON_CLIENTES` |

### Precios

| Regla | Error |
|---|---|
| De 0 en adelante, hasta 4 decimales. Hasta 200 por pedido y sin repetidos | `GEN_SOLICITUD_INVALIDA` |
| Un artículo tiene un solo precio por lista | `LPR_PRECIO_DUPLICADO` |
| El artículo existe | `LPR_REFERENCIA_INEXISTENTE` |
| Cada precio que se modifica es de esa lista | `LPR_PRECIO_NO_ENCONTRADO` |
| Si otro usuario cambió un precio, no se pisa | `LPR_PRECIO_MODIFICADO`, uno por artículo |

### Listas del cliente

| Regla | Error |
|---|---|
| Solo se asignan listas activas | `LPR_REFERENCIA_INEXISTENTE` |
| La misma lista no se asigna dos veces | `LPR_LISTA_YA_ASIGNADA` |
| Al comprar solo se usa una de las suyas, activa y en la moneda de la venta | `LPR_LISTA_NO_DISPONIBLE` |

Desactivar una lista no se la quita a los clientes: dejan de usarla mientras esté inactiva.

## Cómo se cargan y modifican los precios

Las dos operaciones son por lote y **todo o nada**: si una fila falla no se guarda ninguna, y vuelven todos los errores.

- **Cargar** (`POST`): `{ "precios": [ { "articuloId": 10, "precio": 1500.50 } ] }`, para artículos que no están en la lista.
- **Modificar** (`PUT`): `{ "precios": [ { "detalleId": 7, "precio": 1600, "rowVersion": "AAAAAAAAB9E=" } ] }`, **solo con
  las filas que cambiaron**. No es el estado final: lo que no se envía queda igual.

Las dos devuelven las filas con su `rowVersion` nueva. Ninguna toca la versión de la lista, así que dos usuarios pueden
editar precios distintos de la misma lista a la vez.

Si justo otro guarda entre la validación y el guardado, el error es `GEN_REGISTRO_MODIFICADO`, sin nombrar el artículo.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/listas-precio?incluirInactivas=` | `LISTAS_PRECIO_VER` | Listas activas, por código; con `true`, también las inactivas |
| `GET MIGASOFT/listas-precio/{id}` | `LISTAS_PRECIO_VER` | Una lista, sin sus precios |
| `POST MIGASOFT/listas-precio` | `LISTAS_PRECIO_ALTA` | Alta |
| `PUT MIGASOFT/listas-precio/{id}` | `LISTAS_PRECIO_MODIFICAR` | Modifica la lista (`activo` y `esPredeterminada` son obligatorios) |
| `DELETE MIGASOFT/listas-precio/{id}?rowVersion=` | `LISTAS_PRECIO_BAJA` | Baja lógica |
| `GET MIGASOFT/listas-precio/{listaPrecioId}/precios?q=&pagina=&tamanio=` | `LISTAS_PRECIO_VER` | Precios de la lista, paginados |
| `POST MIGASOFT/listas-precio/{listaPrecioId}/precios` | `LISTAS_PRECIO_MODIFICAR` | Carga precios nuevos |
| `PUT MIGASOFT/listas-precio/{listaPrecioId}/precios` | `LISTAS_PRECIO_MODIFICAR` | Modifica precios cargados |
| `DELETE MIGASOFT/listas-precio/{listaPrecioId}/precios/{detalleId}?rowVersion=` | `LISTAS_PRECIO_MODIFICAR` | Quita un precio |
| `GET MIGASOFT/clientes/{clienteId}/listas-precio?incluirInactivas=` | `LISTAS_PRECIO_VER` | Las listas que el cliente puede usar |
| `POST MIGASOFT/clientes/{clienteId}/listas-precio` | `LISTAS_PRECIO_MODIFICAR` | Le asigna una lista |
| `DELETE MIGASOFT/clientes/{clienteId}/listas-precio/{listaPrecioId}` | `LISTAS_PRECIO_MODIFICAR` | Le quita una lista |
| `GET MIGASOFT/clientes/{clienteId}/precios?articuloId=&monedaId=&listaPrecioId=` | `LISTAS_PRECIO_VER` | Qué precio paga por cada artículo, hasta 200 |
