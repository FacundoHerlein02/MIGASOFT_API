# Catálogos e impuestos

Tablas de referencia que llenan los combos de las pantallas. Se leen con token y **sin permiso**: cualquier usuario
logueado las necesita.

## Dos clases de catálogo

| Clase | Qué es | Ejemplos | Escritura |
|---|---|---|---|
| **De sistema** | El código o una regla lee sus valores: cambiarlos cambia stock, deudas o comprobantes en silencio | Alícuotas de IVA, tipos de movimiento de envase (`S`/`R`), tipos de ajuste de stock | **Solo por script** versionado en `DataBase/`. Nunca ABM ni endpoints de escritura |
| **De negocio** | Nadie depende de sus valores | Tipos de artículo, unidades de medida; a futuro bancos, marcas de tarjeta | Pueden tener ABM con `CATALOGOS_ALTA` / `_MODIFICAR` / `_BAJA` |

Antes de armar el ABM de un catálogo, verificá que el código no dependa de sus valores. Si depende, es de sistema.

## Qué hay en cada módulo

| Módulo | Tablas |
|---|---|
| `BizCatalogos` | Moneda, Sucursal, Provincia, Localidad |
| `BizImpuestos` | AlicuotaIVA, CategoriaIVA |
| `BizArticulos` | ArticuloTipo, UnidadMedida |
| `BizClientes` | TipoDireccion, TipoContacto |

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/alicuotas-iva` | Token | Alícuotas vigentes, por porcentaje |
| `GET MIGASOFT/tipos-articulo` | Token | Tipos de artículo vigentes, por descripción |
| `GET MIGASOFT/unidades-medida` | Token | Unidades de medida vigentes, por descripción |
| `GET MIGASOFT/movimientos-stock/tipos-ajuste` | Token | Tipos de ajuste de stock cargables a mano |
| `GET MIGASOFT/envases/tipos-movimiento` | Token | Tipos de movimiento de envase |

Todavía **no tienen endpoint**: monedas, sucursales, provincias, localidades, categorías de IVA, tipos de dirección y
tipos de contacto. Sus ids salen de la semilla de la base (`DataBase/Tablas`).
