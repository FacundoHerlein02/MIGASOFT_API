# 3. Convenciones

Reglas que valen para **todos** los endpoints. Si un módulo se aparta de alguna, lo dice su doc.

## Resumen

| Tema | Regla |
|---|---|
| Formato | JSON, propiedades en `camelCase` |
| Respuesta | Siempre `ApiResponse<T>`: `isSuccess`, `data`, `message`, `errors` |
| Errores | Código estable `<ÁREA>_<MOTIVO>` + status HTTP según el tipo |
| Fechas de negocio | `DateOnly` → `"2026-12-08"` |
| Fechas de auditoría y vencimientos | `*Utc` → ISO 8601 en UTC |
| Búsqueda por texto | `GET .../buscar?q=&limite=` |
| Listas grandes | `?pagina=&tamanio=` (máximo 200 por página) |
| Concurrencia | `rowVersion` en el GET, de vuelta en el PUT y el DELETE |
| Versionado | No hay versión en la URL: el contrato se protege con una foto (ver abajo) |
| Tamaño y tiempo | 1 MB por body, 30 segundos por request |

## Respuesta

Toda acción devuelve el mismo sobre, con éxito o con error:

```json
{ "isSuccess": true, "data": { "id": 15, "...": "..." }, "message": "Cliente creado.", "errors": null }
```

```json
{
  "isSuccess": false,
  "data": null,
  "message": "Stock insuficiente. No se puede realizar la operación.",
  "errors": [ { "code": "ENV_STOCK_INSUFICIENTE", "type": "Business", "message": "...", "field": null } ]
}
```

- `message` es el del **primer** error; `errors` trae todos (las validaciones independientes se acumulan).
- `field` viene solo en los errores de validación de entrada (400 `GEN_SOLICITUD_INVALIDA`).
- **La UI decide por `code`, nunca por `message`.** El código no cambia; el mensaje sí puede cambiar.

> **Por qué no Problem Details (RFC 9457).** Es el estándar de ASP.NET para errores, pero esta API usa `ApiResponse`
> desde el principio y la UI lo deserializa así. Pasar a Problem Details es un cambio de contrato: rompería la UI.

### Status HTTP

| Status | `type` | Cuándo |
|---|---|---|
| 200 | — | Consulta, modificación o baja correcta |
| 201 | — | Alta correcta. Trae el header `Location` con la URL del recurso nuevo |
| 400 | `Validation` | La entrada está mal formada o incompleta |
| 401 | `Unauthorized` | Sin token, token inválido, credenciales incorrectas o usuario bloqueado |
| 403 | `Forbidden` | Token válido pero falta el permiso, o la clave es temporal |
| 404 | `NotFound` | Un recurso pedido **por id** no existe. Una búsqueda sin resultados es una lista vacía, no 404 |
| 409 | `Conflict` | Choca con el estado actual: duplicado o registro modificado por otro |
| 413 | `PayloadTooLarge` | El body supera 1 MB |
| 422 | `Business` | La entrada es válida pero rompe una regla de negocio |
| 429 | `TooManyRequests` | Superó el límite de ingresos por minuto |
| 500 | `Unexpected` | Excepción no manejada. En Development trae el mensaje; afuera, un `TraceId` para buscar en el log |
| 504 | `Timeout` | El request tardó más de 30 segundos y se canceló (con su consulta SQL) |

Todos los códigos están en [Códigos de error](06_Codigos_de_error.md).

## Fechas

| Tipo | Ejemplo | Uso |
|---|---|---|
| `DateOnly` | `"2026-12-08"` | Fechas de negocio: nacimiento, filtros `desde`/`hasta` del kardex |
| `DateTime` con sufijo `Utc` | `"2026-12-08T13:15:00"` | Vencimientos de token y sesión, auditoría |

Los campos que terminan en `Utc` están **siempre en UTC**, aunque el valor llegue sin la `Z`. Convertilos a hora local
en el cliente. La API calcula "hoy" (la fecha de un ajuste o una transferencia) con la zona configurada en
`appsettings.json` → `ZonaHoraria`, no con la del cliente.

## Rutas

| Operación | Ejemplo | OK |
|---|---|---|
| Traer uno | `GET MIGASOFT/envases/{id}` | 200 |
| Listar | `GET MIGASOFT/envases` (filtros opcionales por query) | 200 |
| Buscar por texto | `GET MIGASOFT/envases/buscar?q=&limite=` | 200 (lista vacía si no hay) |
| Alta | `POST MIGASOFT/envases` | 201 + `Location` |
| Modificación | `PUT MIGASOFT/envases/{id}` | 200 |
| Baja | `DELETE MIGASOFT/envases/{id}?rowVersion=` | 200 |
| Hijo de otro recurso | `GET MIGASOFT/clientes/{clienteId}/cuentas-corrientes` | 200 |

Recursos en plural, minúscula y `kebab-case`; sin verbos en la URL. Las bajas son **lógicas**: el registro queda en la
base con `Deleted*` y deja de aparecer en búsquedas y combos.

## Búsquedas por texto

`GET .../buscar?q=<texto>&limite=<n>` devuelve una lista corta para un selector, nunca la tabla completa.

| Módulo | Texto mínimo | `limite` |
|---|---|---|
| Artículos | 1 carácter (un código puede ser `"1"`) | 1 a 100 |
| Clientes, envases | 2 caracteres | mayor a 0 |
| Cuentas corrientes, usuarios | 2 caracteres | 1 a 100 |

Fuera de esos rangos: 400 `GEN_PARAMETROS_INVALIDOS`.

## Paginación

Los listados que pueden crecer sin tope (stock y kardex de artículos, precios de una lista) se paginan:

```http
GET /MIGASOFT/articulos/kardex?sucursalId=1&desde=2026-12-01&pagina=2&tamanio=50
```

| Parámetro | Default | Regla |
|---|---|---|
| `pagina` | 1 | Desde 1 |
| `tamanio` | 50 | 1 a 200 |

La respuesta trae la página y el total, para armar el paginador:

```json
{ "items": [ ], "pagina": 2, "tamanio": 50, "total": 734 }
```

Parámetros fuera de rango (o `desde` posterior a `hasta`): 400 `GEN_PARAMETROS_INVALIDOS`.

> Deuda conocida: `GET MIGASOFT/envases` y `GET MIGASOFT/envases/movimientos` todavía no paginan.

## Concurrencia optimista (`rowVersion`)

Las entidades que se editan desde una pantalla (cliente, envase, artículo, cuenta corriente, autorizado, lista
de precios, usuario, grupo, sucursal, punto de venta, localidad,
condición de venta, marca de tarjeta, plan de financiación) traen `rowVersion` en el GET. Para no pisar el cambio de otro usuario:

1. El GET devuelve `rowVersion` (un `byte[]`, que en JSON viaja como texto Base64).
2. El PUT la manda en el body; el DELETE, en la query (`?rowVersion=`, **URL-encoded**: Base64 lleva `+`, `/` y `=`).
3. Si otro la cambió en el medio: 409 `GEN_REGISTRO_MODIFICADO` → recargar y reintentar.
4. Sin versión: 400 `GEN_VERSION_REQUERIDA`.

Los precios de una lista tienen cada uno su versión y se modifican por lote: si alguno cambió, 409
`LPR_PRECIO_MODIFICADO` por cada artículo en conflicto (ver [Listas de precio](Modulos/ListasPrecio.md)).

## Modificación de un agregado (PUT con estado final)

El PUT de un cliente o un artículo recibe **el estado final completo** de sus hijos (direcciones, contactos, códigos):

| El hijo viene... | Resultado |
|---|---|
| con `id` | Se modifica |
| sin `id` | Se inserta |
| no viene | Se da de baja (lógica) |

Un `id` que no pertenece al agregado, o repetido, responde 400 (`CLI_FILA_INVALIDA`, `ART_FILA_INVALIDA`).

## Versionado y contrato

No hay `/v1/` en la URL ni headers de versión: hay un solo consumidor y se despliega junto con la API. En cambio, el
contrato está congelado en un test:

- `Source/Tests/TestsIntegracion/Contrato/ContratoApi.aprobado.json` es la foto del `swagger.json`.
- Si cambiás un request, un DTO o una ruta, el test falla. Si el cambio es a propósito, aprobá la foto nueva
  (reemplazá el `.aprobado.json` por el `.recibido.json`), **avisá** y anotalo en el [Changelog](07_Changelog.md).

### El contrato es sagrado

La UI deserializa sin validación: un campo renombrado o quitado **no da error, llega vacío**. Agregar un campo
opcional es seguro; renombrar, quitar o cambiar el tipo de uno rompe la UI en silencio.

## Topes de cada request

| Tope | Valor | Respuesta |
|---|---|---|
| Tamaño del body | 1 MB (`Limites:BytesPorRequest`) | 413 `GEN_SOLICITUD_DEMASIADO_GRANDE` |
| Tiempo | 30 s (`Limites:SegundosPorRequest`) | 504 `GEN_TIEMPO_AGOTADO` |
| Largo de cada texto | Lo fija el validador de cada campo | 400 `GEN_SOLICITUD_INVALIDA` con `field` |

## Encabezados de respuesta

Toda respuesta lleva `Cache-Control: no-store` (hay tokens y datos de clientes), `X-Content-Type-Options: nosniff`,
`X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` y una CSP cerrada. HSTS fuera de Development.

Siguiente: [Quickstart](04_Quickstart.md).
