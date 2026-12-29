# Catálogos e impuestos

Tablas de referencia que llenan los combos de las pantallas, más las sucursales de la empresa. Se leen con token y
**sin permiso**: cualquier usuario logueado las necesita. Solo sucursales y localidades se administran desde la API.

## Conceptos

| Clase | Qué es | Ejemplos | Escritura |
|---|---|---|---|
| **De sistema** | El código o una regla lee sus valores: cambiarlos cambia stock, deudas o comprobantes en silencio | Monedas, categorías y alícuotas de IVA, tipos de movimiento de envase (`S`/`R`), tipos de ajuste de stock | **Solo por script** versionado en `DataBase/`. Nunca ABM ni endpoints de escritura |
| **De negocio** | Nadie depende de sus valores | Localidades, tipos de artículo, unidades de medida; a futuro bancos, marcas de tarjeta | Pueden tener ABM con `CATALOGOS_ALTA` / `_MODIFICAR` / `_BAJA` |
| **Sucursal** | No es un catálogo cualquiera: su prefijo numera los documentos y guarda stock | — | ABM con permisos propios: `SUCURSALES_ALTA` / `_MODIFICAR` / `_BAJA` |

Antes de armar el ABM de un catálogo, verificá que el código no dependa de sus valores. Si depende, es de sistema.

## Qué hay en cada módulo

| Módulo | Tablas | Datos iniciales |
|---|---|---|
| `BizCatalogos` | Moneda, Provincia | ARS y USD; las 24 provincias |
| `BizCatalogos` | Sucursal, Localidad | Ninguno: se cargan desde la API |
| `BizImpuestos` | AlicuotaIVA, CategoriaIVA | 0, 10,5, 21 y 27 %; `RI`, `MO`, `EX` y `CF` |
| `BizArticulos` | ArticuloTipo, UnidadMedida | Sí |
| `BizClientes` | TipoDireccion, TipoContacto | Sí |

Los códigos de moneda son ISO 4217 y los de categoría de IVA son internos. Los de ARCA se agregan con la factura
electrónica.

## Reglas

### Sucursales

| Regla | Error |
|---|---|
| Código y descripción no se repiten entre las vigentes | `CAT_SUCURSAL_CODIGO_EN_USO`, `CAT_SUCURSAL_DESCRIPCION_EN_USO` |
| El prefijo no se repite **nunca**, ni con una sucursal dada de baja: sus documentos siguen existiendo | `CAT_SUCURSAL_PREFIJO_EN_USO` |
| El prefijo se puede corregir hasta que la sucursal emite su primer documento; después no cambia | `CAT_SUCURSAL_PREFIJO_USADO` |
| El prefijo lleva de 1 a 10 números o mayúsculas, sin guiones ni espacios | `GEN_SOLICITUD_INVALIDA` |
| No se da de baja con stock de artículos o de envases: quedaría trabado | `CAT_SUCURSAL_CON_STOCK` |

Los datos repetidos se informan todos juntos. Las series de numeración no se cargan: se crean solas con el primer
documento (ver [Documentos](Documentos.md)).

### Localidades

| Regla | Error |
|---|---|
| El nombre no se repite en la provincia, sin distinguir tildes ni mayúsculas | `CAT_LOCALIDAD_DUPLICADA` |
| La provincia existe | `CAT_REFERENCIA_INEXISTENTE` |
| La provincia no cambia después del alta: mudaría las direcciones de los clientes que ya la usan | — |
| No se da de baja si la usa un cliente vigente | `CAT_LOCALIDAD_EN_USO` |
| Desactivada no aparece en la lista, pero los clientes que ya la usan la conservan | — |

Ninguno de los dos usa `rowVersion`: sus tablas no tienen esa columna. Si dos usuarios editan el mismo registro a la
vez, queda el último cambio.

## Endpoints

### Solo lectura

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/monedas` | Token | Monedas activas, por código |
| `GET MIGASOFT/categorias-iva` | Token | Categorías de IVA de los clientes, por descripción |
| `GET MIGASOFT/alicuotas-iva` | Token | Alícuotas vigentes, por porcentaje |
| `GET MIGASOFT/provincias` | Token | Provincias activas, por nombre |
| `GET MIGASOFT/tipos-direccion` | Token | Tipos de dirección activos, por descripción |
| `GET MIGASOFT/tipos-contacto` | Token | Tipos de contacto activos, con el formato que valida su valor |
| `GET MIGASOFT/tipos-articulo` | Token | Tipos de artículo vigentes, por descripción |
| `GET MIGASOFT/unidades-medida` | Token | Unidades de medida vigentes, por descripción |
| `GET MIGASOFT/movimientos-stock/tipos-ajuste` | Token | Tipos de ajuste de stock cargables a mano |
| `GET MIGASOFT/envases/tipos-movimiento` | Token | Tipos de movimiento de envase |

### Sucursales y localidades

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/sucursales` | Token | Sucursales vigentes, por código |
| `GET MIGASOFT/sucursales/{id}` | Token | Una sucursal |
| `POST MIGASOFT/sucursales` | `SUCURSALES_ALTA` | Alta |
| `PUT MIGASOFT/sucursales/{id}` | `SUCURSALES_MODIFICAR` | Modifica código, descripción y, si todavía no se usó, el prefijo |
| `DELETE MIGASOFT/sucursales/{id}` | `SUCURSALES_BAJA` | Baja lógica |
| `GET MIGASOFT/provincias/{provinciaId}/localidades?incluirInactivas=` | Token | Localidades activas de la provincia, por nombre; con `true`, también las inactivas |
| `GET MIGASOFT/localidades/{id}` | Token | Una localidad, activa o no |
| `POST MIGASOFT/localidades` | `CATALOGOS_ALTA` | Alta |
| `PUT MIGASOFT/localidades/{id}` | `CATALOGOS_MODIFICAR` | Modifica nombre y si está activa (`activo` es obligatorio) |
| `DELETE MIGASOFT/localidades/{id}` | `CATALOGOS_BAJA` | Baja lógica |
