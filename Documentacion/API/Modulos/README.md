# Módulos

Cada módulo de negocio es un proyecto `Business/Biz<Área>` (reglas y casos de uso) con su par `DataClass/DC<Área>`
(persistencia). Los controllers viven en `ApiWeb/Controllers/<Área>`.

## Mapa

| Módulo | Proyecto | Endpoints | Doc |
|---|---|---|---|
| Seguridad | `BizSeguridad` | Sí | [Seguridad.md](Seguridad.md) |
| Clientes | `BizClientes` | Sí | [Clientes.md](Clientes.md) |
| Cuentas corrientes | `BizCuentasCorrientes` | Sí | [CuentasCorrientes.md](CuentasCorrientes.md) |
| Artículos y stock | `BizArticulos` | Sí | [Articulos.md](Articulos.md) |
| Documentos | `BizDocumentos` | No (lo usan otros módulos) | [Documentos.md](Documentos.md) |
| Envases | `BizEnvases` | Sí | [Envases.md](Envases.md) |
| Catálogos e impuestos | `BizCatalogos`, `BizImpuestos` | Sí | [Catalogos.md](Catalogos.md) |
| Listas de precio | `BizListaPrecio` | Sí | [ListasPrecio.md](ListasPrecio.md) |
| Facturación | `BizFacturacion` | Facturas de contado y con tarjeta, su consulta, y los catálogos con los que se cobra | [Facturacion.md](Facturacion.md) |
| Tesorería | `BizTesoreria` | Todavía no | — |

Tesorería tiene tablas y entidades pero ningún endpoint: se documenta cuando se construya.

## Quién depende de quién

Las dependencias entre módulos van **en un solo sentido**, nunca en ciclo:

```
BizClientes ──────────► BizCuentasCorrientes      (el alta de cliente crea su cuenta)
BizArticulos ─────────► BizDocumentos             (ajustes y transferencias emiten documentos)
BizFacturacion ───────► BizArticulos, BizDocumentos, BizListaPrecio   (la venta mueve stock, numera y busca precios)
BizArticulos, BizClientes, BizFacturacion ──► BizImpuestos            (tratamientos y categorías de IVA)
Todos ────────────────► BizCore                    (Result, errores, puertos genéricos)
```

Nadie referencia a `BizFacturacion`.

`BizCuentasCorrientes` conoce al cliente solo por su `ClienteId`; `BizDocumentos` no referencia a ningún otro `Biz`.
`BizListaPrecio` tampoco: conoce al cliente, al artículo y a la moneda solo por su id.

## Criterio de pertenencia

Una entidad va al módulo **dueño de su ciclo de vida**, no al de la tabla a la que apunta. Ejemplo: un cheque existe
aunque no haya comprobante (Tesorería); un medio de pago de un comprobante no existe sin el comprobante (Facturación).

## Qué tiene cada doc de módulo

1. **Para qué sirve**, en un párrafo.
2. **Conceptos**: el vocabulario del dominio.
3. **Reglas**: lo que la API garantiza y los códigos de error que lo hacen cumplir.
4. **Endpoints**: índice corto con el permiso que exige cada uno. El detalle está en Swagger
   ([Referencia](../05_Referencia_de_endpoints.md)).
