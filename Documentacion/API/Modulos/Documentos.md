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
| Serie interna (`SecuenciaNumerica`) | El contador de un tipo en una sucursal (y en un año, si corta por año) |
| Serie fiscal (`SecuenciaNumerica`) | El contador de un tipo en un punto de venta. La comparten todas las sucursales que lo usan y nunca corta por año |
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
- El bloqueo es de **una sola fila**: solo esperan dos emisiones de la misma serie. En la interna nunca se esperan dos
  sucursales; en la fiscal sí, si comparten el punto de venta y emiten el mismo tipo a la vez.
- Si el número tomado ya existe (contador desincronizado, por ejemplo cambiado a mano), responde 409
  `DOC_NUMERO_EN_USO` (en la fiscal, antes salta `DOC_NUMERACION_DESINCRONIZADA`) y quien emite deshace todo. **El número nunca se saltea solo**: un hueco lo revisa una persona.

## Numeración fiscal

Facturas y notas (objeto `COMPROBANTE`) se numeran con el punto de venta de la sucursal que emite
(`Sucursal.PuntoVentaId`, ver [Catálogos](Catalogos.md#puntos-de-venta)). Las facturas las emite
[Facturación](Facturacion.md#cómo-se-emite-una-factura); las notas, todavía ningún endpoint. ARCA autoriza solo el número siguiente al último, así que un error acá traba a todos los comprobantes que
vienen después. Por eso, además de las reglas de arriba:

| Regla | Error |
|---|---|
| La sucursal tiene un punto de venta | `DOC_SUCURSAL_SIN_PUNTO_VENTA` |
| Ese punto de venta está activo | `DOC_PUNTO_VENTA_INACTIVO` |
| El número es el siguiente al último emitido de ese tipo y punto de venta: ni repetido ni con un hueco | `DOC_NUMERACION_DESINCRONIZADA` |
| La fecha no es anterior a la de ese último comprobante | `DOC_FECHA_ANTERIOR` |
| La fecha no es posterior a la de hoy: dejaría trabados a los siguientes hasta ese día | `DOC_FECHA_FUTURA` |
| Mientras se emite, nadie cambia el número del punto de venta | `CAT_PUNTO_VENTA_NUMERO_USADO` |

Tomar un número sin una transacción abierta lanza una excepción: es un error de programación que dejaría un hueco.

### Empezar desde un número que no es el 1

Hace falta solo si el punto de venta ya emitió con otro sistema. Se carga el contador **antes de emitir el primer
comprobante**, una vez por cada tipo, con el último número ya usado:

```sql
-- Punto de venta 1, factura B: la última emitida fue la 1500 y la próxima va a ser la 1501.
INSERT INTO SecuenciaNumerica (ObjetoId, TipoComprobanteId, PuntoVenta, UltimoNumero, CreateUserId)
SELECT o.Id, t.Id, 1, 1500, 1
FROM SecuenciaObjeto o CROSS JOIN TipoComprobante t
WHERE o.Codigo = 'COMPROBANTE' AND t.Codigo = 'FACTB';
```

Los códigos son `FACTA`, `FACTB`, `FACTC`, `NCA`, `NCB`, `NCC`, `NDA`, `NDB` y `NDC`. Con comprobantes ya emitidos el
contador no se puede adelantar ni atrasar: la API responde `DOC_NUMERACION_DESINCRONIZADA` hasta que `UltimoNumero` vuelva
a ser el del último emitido. Por eso dos sistemas no pueden emitir a la vez con el mismo punto de venta.

## Para quien emite documentos

1. Abrí la transacción del caso de uso con `IUnitOfWork.ExecuteInTransactionAsync`.
2. Pedile el documento a `EmisorDocumentos` (objeto, tipo, sucursal y fecha). El objeto decide si la serie es interna o
   fiscal. En una emisión fiscal, mantené corta la transacción: otra sucursal puede estar esperando el número.
3. Grabá lo propio (líneas, kardex) apuntando al `Id` del documento.
4. Si algo falla, devolvé `Failure`: el rollback deshace el documento y el número.
