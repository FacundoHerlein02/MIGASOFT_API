# Documentos y numeración

La identidad y la numeración de **todo** documento del sistema. No tiene endpoints propios: lo usan los módulos que
emiten documentos (hoy, [Artículos y stock](Articulos.md); mañana, Facturación). Es un módulo base: no referencia a
ningún otro `Biz`.

## Conceptos

| Concepto | Qué es |
|---|---|
| `Documento` | Cabecera común: tipo, serie, sucursal, punto de venta o prefijo, número, fecha, origen y anulación |
| Subtipo | Tabla hija 1 a 1 que comparte el `Id` del documento: `Comprobante` (clientes) hoy; `MovimientoStock` y `ComprobanteProveedor` cuando tengan datos propios |
| Tipo de comprobante | Qué documento es (`AJI`, `TRS`…) y a qué grupo pertenece |
| Serie (`SecuenciaNumerica`) | El contador de un tipo en una sucursal (y en un año, si corta por año) |
| Prefijo | De la sucursal (`Sucursal.Prefijo`), único y nunca reutilizado. Lo comparten todos sus tipos de documento |

Kardex, caja y asientos apuntan a `Documento` con **una sola FK**. Un documento de stock sin datos propios es un
`Documento` sin hija; lo distingue el grupo de su tipo. La anulación es de la cabecera.

## Reglas

- La identidad (tipo + punto de venta o prefijo + año + número) es **única para siempre**.
- `Documento.Anio` copia el de la serie: 0 si el objeto no corta por año (`MOVIMIENTO_STOCK`); el año del documento si
  corta (así el contador vuelve a 1 cada año).
- **Nadie crea series a mano.** `EmisorDocumentos` busca o crea la serie, toma el número con un `UPDATE` atómico y
  graba el `Documento`, dentro de la transacción del caso de uso que emite. Si esa transacción se deshace, el número
  no se pierde.
- El bloqueo es de **una sola fila**: solo esperan dos emisiones de la misma serie, nunca dos sucursales.
- Si el número tomado ya existe (contador desincronizado, por ejemplo cambiado a mano), responde 409
  `DOC_NUMERO_EN_USO` y quien emite deshace todo. **El número nunca se saltea solo**: un hueco lo revisa una persona.

## Para quien emite documentos

1. Abrí la transacción del caso de uso con `IUnitOfWork.ExecuteInTransactionAsync`.
2. Pedile el documento a `EmisorDocumentos` (tipo y sucursal).
3. Grabá lo propio (líneas, kardex) apuntando al `Id` del documento.
4. Si algo falla, devolvé `Failure`: el rollback deshace el documento y el número.
