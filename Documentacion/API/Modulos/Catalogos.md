# Catálogos e impuestos

Tablas de referencia que llenan los combos de las pantallas, más las sucursales de la empresa. Se leen con token y
**sin permiso**: cualquier usuario logueado las necesita. De los de este documento, solo sucursales, puntos de
venta y localidades se administran desde la API. Los de venta (condiciones, medios de pago, tarjetas y planes) están en
[Facturación](Facturacion.md).

## Conceptos

| Clase | Qué es | Ejemplos | Escritura |
|---|---|---|---|
| **De sistema** | El código o una regla lee sus valores: cambiarlos cambia stock, deudas o comprobantes en silencio | Monedas, categorías y alícuotas de IVA, tipos de movimiento de envase (`S`/`R`), tipos de ajuste de stock, condiciones de venta, medios de pago | **Solo por script** versionado en `DataBase/`. Nunca ABM ni endpoints de escritura, salvo el [descuento de la condición de venta](Facturacion.md#reglas) |
| **De negocio** | Nadie depende de sus valores | Localidades, tipos de artículo, unidades de medida; a futuro, bancos | Pueden tener ABM con `CATALOGOS_ALTA` / `_MODIFICAR` / `_BAJA` |
| **Sucursal** | No es un catálogo cualquiera: su prefijo numera los documentos y guarda stock | — | ABM con permisos propios: `SUCURSALES_ALTA` / `_MODIFICAR` / `_BAJA` |
| **Punto de venta** | El número dado de alta en ARCA, que numera los comprobantes fiscales | — | ABM con los mismos permisos que las sucursales |

Antes de armar el ABM de un catálogo, verificá que el código no dependa de sus valores. Si depende, es de sistema.

## Qué hay en cada módulo

| Módulo | Tablas | Datos iniciales |
|---|---|---|
| `BizCatalogos` | Moneda, Provincia | ARS y USD; las 24 provincias |
| `BizCatalogos` | Sucursal, PuntoVenta, Localidad | Ninguno: se cargan desde la API |
| `BizImpuestos` | AlicuotaIVA, CategoriaIVA | 0, 10,5, 21 y 27 %; las 11 [categorías de IVA](#categorías-de-iva) de ARCA |
| `BizArticulos` | ArticuloTipo, UnidadMedida | Sí |
| `BizClientes` | TipoDireccion, TipoContacto | Sí |

Los códigos de moneda son ISO 4217; los de ARCA se agregan con la factura electrónica.

### Categorías de IVA

Son las condiciones que ARCA admite para quien recibe un comprobante. La letra es la que corresponde cuando la empresa que vende es
responsable inscripta.

| Código | Condición | Código de ARCA | Letra |
|---|---|---|---|
| `RI` | Responsable Inscripto | 1 | A |
| `EX` | Exento | 4 | B |
| `CF` | Consumidor Final | 5 | B |
| `MO` | Monotributo | 6 | A |
| `NC` | No Categorizado | 7 | B |
| `PE` | Proveedor del Exterior | 8 | B |
| `CE` | Cliente del Exterior | 9 | B |
| `IL` | IVA Liberado Ley 19.640 | 10 | B |
| `MS` | Monotributista Social | 13 | A |
| `NA` | IVA No Alcanzado | 15 | B |
| `MP` | Monotributo Trabajador Independiente Promovido | 16 | A |

## Reglas

### Sucursales

| Regla | Error |
|---|---|
| Código y descripción no se repiten entre las vigentes | `CAT_SUCURSAL_CODIGO_EN_USO`, `CAT_SUCURSAL_DESCRIPCION_EN_USO` |
| El prefijo no se repite **nunca**, ni con una sucursal dada de baja: sus documentos siguen existiendo | `CAT_SUCURSAL_PREFIJO_EN_USO` |
| El prefijo se puede corregir hasta que la sucursal emite su primer documento; después no cambia | `CAT_SUCURSAL_PREFIJO_USADO` |
| El prefijo lleva de 1 a 10 números o mayúsculas, sin guiones ni espacios | `GEN_SOLICITUD_INVALIDA` |
| No se da de baja con stock de artículos o de envases: quedaría trabado | `CAT_SUCURSAL_CON_STOCK` |
| El punto de venta (`puntoVentaId`) es opcional; al asignarlo tiene que estar activo. Sin él no emite comprobantes fiscales | `CAT_REFERENCIA_INEXISTENTE` |
| El [cliente consumidor final](Clientes.md#el-cliente-consumidor-final) (`clienteConsumidorFinalId`) es opcional; al asignarlo tiene que estar activo y marcado como tal. Varias sucursales pueden compartirlo | `CAT_REFERENCIA_INEXISTENTE` |

Los datos repetidos se informan todos juntos. Las series de numeración no se cargan: se crean solas con el primer
documento (ver [Documentos](Documentos.md)).

El `PUT` lleva el estado final: sin `puntoVentaId` la sucursal se queda sin punto de venta, y sin
`clienteConsumidorFinalId`, sin consumidor final. Cambiarlo no toca las facturas ya emitidas.

### Puntos de venta

| Regla | Error |
|---|---|
| El número va de 1 a 9999 | `GEN_SOLICITUD_INVALIDA` |
| El número no se repite **nunca**, ni con uno dado de baja: ARCA no deja volver a usarlo | `CAT_PUNTO_VENTA_NUMERO_EN_USO` |
| El número se puede corregir hasta que tiene un contador: lo crea el primer comprobante o la carga a mano del número inicial. Después no cambia | `CAT_PUNTO_VENTA_NUMERO_USADO` |
| No se da de baja si lo usa una sucursal vigente | `CAT_PUNTO_VENTA_EN_USO` |

Varias sucursales pueden usar el mismo. Si una cambia de punto de venta, lo ya emitido conserva el suyo. Inactivo no
emite, pero las sucursales que lo tienen se pueden seguir editando. Cómo numera:
[Documentos](Documentos.md#numeración-fiscal).

### Localidades

| Regla | Error |
|---|---|
| El nombre no se repite en la provincia, sin distinguir tildes ni mayúsculas | `CAT_LOCALIDAD_DUPLICADA` |
| La provincia existe | `CAT_REFERENCIA_INEXISTENTE` |
| La provincia no cambia después del alta: mudaría las direcciones de los clientes que ya la usan | — |
| No se da de baja si la usa un cliente vigente | `CAT_LOCALIDAD_EN_USO` |
| Desactivada no aparece en la lista, pero los clientes que ya la usan la conservan | — |

Los tres usan `rowVersion` en el `PUT` y el `DELETE` (ver
[Concurrencia](../03_Convenciones.md#concurrencia-optimista-rowversion)).

## Endpoints

### Solo lectura

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/monedas` | Token | Monedas activas, por código |
| `GET MIGASOFT/categorias-iva` | Token | Categorías de IVA de los clientes con la letra de su factura, por descripción |
| `GET MIGASOFT/alicuotas-iva` | Token | Alícuotas vigentes, por porcentaje |
| `GET MIGASOFT/provincias` | Token | Provincias activas, por nombre |
| `GET MIGASOFT/tipos-direccion` | Token | Tipos de dirección activos, por descripción |
| `GET MIGASOFT/tipos-contacto` | Token | Tipos de contacto activos, con el formato que valida su valor |
| `GET MIGASOFT/tipos-articulo` | Token | Tipos de artículo vigentes, por descripción |
| `GET MIGASOFT/unidades-medida` | Token | Unidades de medida vigentes, por descripción |
| `GET MIGASOFT/movimientos-stock/tipos-ajuste` | Token | Tipos de ajuste de stock cargables a mano |
| `GET MIGASOFT/envases/tipos-movimiento` | Token | Tipos de movimiento de envase |

### Sucursales, puntos de venta y localidades

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/sucursales` | Token | Sucursales vigentes, por código |
| `GET MIGASOFT/sucursales/{id}` | Token | Una sucursal |
| `POST MIGASOFT/sucursales` | `SUCURSALES_ALTA` | Alta |
| `PUT MIGASOFT/sucursales/{id}` | `SUCURSALES_MODIFICAR` | Modifica código, descripción, punto de venta, consumidor final y, si todavía no se usó, el prefijo |
| `DELETE MIGASOFT/sucursales/{id}?rowVersion=` | `SUCURSALES_BAJA` | Baja lógica |
| `GET MIGASOFT/puntos-venta?incluirInactivos=` | Token | Puntos de venta activos, por número; con `true`, también los inactivos |
| `GET MIGASOFT/puntos-venta/{id}` | Token | Un punto de venta, activo o no |
| `POST MIGASOFT/puntos-venta` | `SUCURSALES_ALTA` | Alta |
| `PUT MIGASOFT/puntos-venta/{id}` | `SUCURSALES_MODIFICAR` | Modifica descripción, si está activo y, si todavía no numeró, el número |
| `DELETE MIGASOFT/puntos-venta/{id}?rowVersion=` | `SUCURSALES_BAJA` | Baja lógica |
| `GET MIGASOFT/provincias/{provinciaId}/localidades?incluirInactivas=` | Token | Localidades activas de la provincia, por nombre; con `true`, también las inactivas |
| `GET MIGASOFT/localidades/{id}` | Token | Una localidad, activa o no |
| `POST MIGASOFT/localidades` | `CATALOGOS_ALTA` | Alta |
| `PUT MIGASOFT/localidades/{id}` | `CATALOGOS_MODIFICAR` | Modifica nombre y si está activa (`activo` es obligatorio) |
| `DELETE MIGASOFT/localidades/{id}?rowVersion=` | `CATALOGOS_BAJA` | Baja lógica |
