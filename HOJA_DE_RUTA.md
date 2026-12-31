# Hoja de ruta — MIGASOFT

Qué está hecho, qué falta, en qué orden conviene seguir y qué hay que decidir antes de cada etapa. Es el punto de
partida para retomar el desarrollo: las reglas de código están en [AGENTS.md](AGENTS.md) y cómo funciona lo que ya
existe, en [Documentacion/API](Documentacion/API/README.md).

> **Verificado contra el código el 2026-12-31** (commit `b55f49a` más los pasos 0, 1 y 2 de la Etapa 2, todavía sin
> commitear): compila con 0 errores y 0 advertencias, 942 tests en verde (355 de unidad, 546 de integración y 41 de
> arquitectura) y 111 endpoints.
> Sin paquetes vulnerables conocidos. Este documento cubre solo la API.

## Resumen

- **La base está terminada**: seguridad, clientes, cuentas corrientes, artículos, stock, envases, numeración y
  listas de precio.
- **Falta vender y cobrar**: facturación, recibos y tesorería tienen tablas y entidades, sin lógica.
- **En curso**: la [Etapa 2](#etapa-2--facturación-sin-arca). Están el esquema, los puntos de venta, la numeración
  fiscal y los catálogos de venta. Todavía no se puede emitir una factura.
- **Próximo paso**: el [paso 3 de la Etapa 2](#pasos-de-la-etapa-2), factura de contado. Antes de escribir código, acordar su
  diseño con el usuario.
- Qué se hizo y cuándo: [Historial](#historial).

## Cómo retomar

1. Leer [Estado actual](#estado-actual) y ubicar la primera etapa sin terminar en [Orden de las etapas](#orden-de-las-etapas).
2. Cerrar las [decisiones pendientes](#decisiones-pendientes) de esa etapa **antes** de escribir código.
3. Comprobar que el punto de partida está sano:

   ```powershell
   dotnet build Source/MIGASOFT_API/MIGASOFT_API.slnx
   dotnet test --solution Source/MIGASOFT_API/MIGASOFT_API.slnx
   ```

4. Seguir la receta "Agregar un endpoint" de `AGENTS.md` §8 y la [lista de cierre](#lista-de-cierre-de-cada-etapa).

Si el entorno todavía no está armado (secretos, base, primer administrador), empezar por
[Introducción](Documentacion/API/01_Introduccion.md).

---

## Estado actual

### API

| Módulo | Estado | Qué hay | Qué le falta |
|---|---|---|---|
| Seguridad | ✅ Completo | Login, sesiones, claves, usuarios, grupos, permisos, menú, comandos de consola | MFA para administradores, antes de producción |
| Clientes | ✅ Completo | Alta, detalle, búsqueda, modificación y baja con direcciones y contactos | — |
| Cuentas corrientes | 🟡 Parcial | ABM de cuentas y autorizados, deuda de cada autorizado | Estado de cuenta, saldo del titular, límite de crédito, imputaciones y mora (Etapas 2 y 3) |
| Artículos y stock | ✅ Completo | ABM con códigos de barras, stock por sucursal, kardex, ajustes, transferencias | Anular un ajuste o una transferencia (ver [Deuda](#deuda-conocida)) |
| Documentos | ✅ Completo | Numeración interna con prefijo de sucursal y fiscal con punto de venta | — |
| Envases | ✅ Completo | ABM, stock, movimientos y deuda de envases | Paginar tres consultas y numeración de control en los movimientos (ver [Deuda](#deuda-conocida)) |
| Impuestos | ✅ Completo | Lectura de alícuotas y categorías de IVA, con datos iniciales | Códigos de ARCA (Etapa 4) |
| Catálogos | ✅ Completo | Lectura de monedas y provincias; ABM de sucursales, puntos de venta y localidades | — |
| Listas de precio | ✅ Completo | ABM, precios por lote, listas de cada cliente y qué precio paga | Opción de menú (con su pantalla) |
| Facturación | 🟡 Parcial | Esquema de la Etapa 2, condiciones de venta con su descuento, medios de pago, y ABM de marcas de tarjeta y planes | Emitir comprobantes (Etapas 2 y 4) |
| Tesorería | 🔴 Solo esquema | 4 tablas y sus entidades | Todo (Etapa 5) |
| Caja, Compras, Reportes, Contabilidad | ⚪ No existen | — | Ver [Módulos nuevos](#módulos-nuevos) |

### Piezas listas para reutilizar

No reimplementarlas: son las que garantizan numeración, stock y atomicidad.

| Pieza | Qué resuelve | Límite actual |
|---|---|---|
| `EmisorDocumentos` (`BizDocumentos`) | Toma el número, interno o fiscal, y guarda el `Documento` | Exige una transacción abierta, que tiene que ser corta. No valida que el tipo corresponda al objeto |
| `RegistradorStock` (`BizArticulos`) | Kardex y stock, sin permitir stock negativo | No valida qué artículos se pueden mover: lo hace quien lo llama |
| `ResolvedorPrecios` (`BizListaPrecio`) | Qué precio paga un cliente por cada artículo, o por qué no se puede vender | Hasta 200 artículos por llamada. No valida que el artículo esté activo |
| `IUnitOfWork` (`BizCore`) | Transacción entre módulos | — |
| `Notificacion` (`BizCore`) | Junta validaciones independientes | El status HTTP sale del primer error |
| `Guardado` (`DCCore`) | `SaveChanges` que traduce choques de versión y de índices únicos a errores | Los repositorios más viejos todavía repiten su propio `catch` |
| `Pagina<T>`, `ReglasPaginacion` (`BizCore`) | Paginación, con máximo de 200 | — |

---

## Orden de las etapas

| # | Etapa | Tamaño | Depende de | Al terminar se puede… |
|---|---|---|---|---|
| 0 | [Puesta a punto](#etapa-0--puesta-a-punto) | Chico | — | Llenar los combos y administrar sucursales |
| 1 | [Listas de precio](#etapa-1--listas-de-precio) | Chico | 0 | Saber a qué precio se vende |
| 2 | [Facturación](#etapa-2--facturación-sin-arca) | Grande | 1 | Vender, mover stock y generar deuda |
| 2b | [Remitos](#etapa-2b--remitos) | Medio | 2 | Entregar ahora y facturar después, varias entregas juntas |
| 3 | [Cobranza](#etapa-3--cobranza) | Medio | 2 | Cobrar y cancelar cuotas |
| 4 | [ARCA](#etapa-4--factura-electrónica-arca) | Grande | 2 | Emitir comprobantes con validez fiscal |
| 5 | [Tesorería y caja](#etapa-5--tesorería-y-caja) | Medio | 3 | Seguir cheques y cerrar la caja del día |
| 6 | [Proveedores y compras](#módulos-nuevos) | Grande | 5 | Ingresar mercadería con su costo y su deuda |
| 7 | [Reportes y contabilidad](#módulos-nuevos) | Grande | 6 | Analizar y asentar |

La Etapa 4 puede adelantarse a la 3: no dependen entre sí. **Sin la Etapa 4 no se puede facturar legalmente en
producción**; sin la 3, la deuda de las ventas a cuenta corriente no se puede cancelar.

---

### Etapa 0 — Puesta a punto

**Código terminado el 2026-12-28.** Etapa cerrada.

- [x] **Corregir la vulnerabilidad de `Microsoft.Bcl.Cryptography`**
      ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)): fijada la 10.0.16 el 2026-12-28. Los
      servidores también necesitan el runtime .NET 10.0.16 o posterior.
- [x] **Exponer los catálogos que faltaban** (con token): monedas, sucursales, provincias, localidades, categorías de
      IVA, tipos de dirección y tipos de contacto.
- [x] **Datos iniciales** en los scripts: `Moneda` (ARS, USD) y `CategoriaIVA` (RI, MO, EX, CF).
- [x] **ABM de Sucursal**, con permisos `SUCURSALES_*`. El `Prefijo` no cambia desde que numeró un documento.
- [x] **ABM de Localidad**, con permisos `CATALOGOS_*`. No trae datos: se cargan desde la API.
- [x] **Aplicar las semillas en la base de desarrollo** (verificado el 2026-12-28). En otra base: correr el bloque `SEEDS` de `Moneda.sql`, `CategoriaIVA.sql`,
      `Permiso.sql` y `GrupoPermiso.sql`, en ese orden. Se pueden volver a correr sin duplicar nada. Con `sqlcmd` hace falta la
      opción `-I`; desde SSMS, nada especial.
- [x] **Sacar MARS** de la connection string de desarrollo, que está en los user-secrets de cada máquina. Los 394 tests
      de integración pasan sin MARS (2026-12-28). Motivo y pasos en
      [MARS y savepoints](Documentacion/Tests/04_MARS_y_savepoints.md).

> `CategoriaIVA` y `Moneda` son **catálogos de sistema**: de ellas dependen la letra del comprobante y las cuentas. Se
> cargan solo por script, sin ABM. Las reglas de cada ABM están en
> [Catálogos](Documentacion/API/Modulos/Catalogos.md).

### Etapa 1 — Listas de precio

**Terminada el 2026-12-28.** Cómo funciona: [Listas de precio](Documentacion/API/Modulos/ListasPrecio.md).

**Objetivo**: dado un artículo y un cliente, saber el precio.

**Ya decidido**

| Tema | Decisión |
|---|---|
| Unidad del precio | Por unidad base del artículo. No hay columna de unidad |
| Edición de precios | El request lleva solo las filas modificadas: `{detalleId, precio, rowVersion}` |
| Conflicto al editar | Todo o nada: el 409 lista los artículos en conflicto |
| Cabecera | Editar un precio no toca la fila de `ListaPrecio` |
| IVA (D2) | El precio se guarda **sin IVA** |
| Varias listas (D3) | Un cliente puede tener varias. Al facturar se elige una de las suyas; si tiene una sola, se usa esa |
| Sin precio (D4) | Cliente sin lista, o artículo que no está en la lista elegida: se usa la lista general predeterminada. Si tampoco está ahí, no se vende |

**Cambio de esquema** (escrito y con tests el 2026-12-28)

| Tabla | Cambio |
|---|---|
| `ListaPrecio` | Columna `EsPredeterminada`: una sola vigente **por moneda** y siempre activa, garantizado por la base |
| `Permiso` | Los cuatro `LISTAS_PRECIO_*` |

`ClienteListaPrecio` no cambia: ya permite varias listas por cliente y no deja repetir la misma.

**A futuro: una predeterminada por sucursal.** Se agrega una tabla con sucursal, moneda y lista, y un paso previo en la
búsqueda: primero la de la sucursal y, si no tiene, la general de la moneda. No obliga a tocar las listas ni los precios
ya cargados, siempre que la predeterminada se resuelva en un solo lugar del código.

**Alcance**

- [x] Aplicar el cambio en la base de desarrollo y correr el scaffold.
- [x] ABM de `ListaPrecio` (código único, moneda, activo, predeterminada, `RowVersion`).
- [x] Precios de una lista: consulta **paginada**, alta, edición por lote y baja.
- [x] Asignar listas a un cliente (`ClienteListaPrecio`) y consultar las que tiene disponibles.
- [x] Resolver el precio de un artículo en la lista elegida, o en la predeterminada (`ResolvedorPrecios`). Lo va a usar
      Facturación.
- [x] Permisos `LISTAS_PRECIO_VER`, `_ALTA`, `_MODIFICAR` y `_BAJA`.
- [ ] Opción de menú: la semilla de `Opcion` solo lleva pantallas que ya existen, así que se agrega con la suya.

**Decidir antes**: nada, D2, D3 y D4 están tomadas.

### Etapa 2 — Facturación (sin ARCA)

**Objetivo**: emitir facturas y notas de crédito y débito que mueven stock y generan deuda, todo en una transacción.

**Estado al 2026-12-30**: esquema, puntos de venta y numeración fiscal terminados. Falta emitir: ver los [pasos](#pasos-de-la-etapa-2).

#### Cómo se guarda un comprobante

`Documento` es la carátula de todo papel que emite el sistema: tipo, número, fecha, sucursal, documento de origen y
anulación. Lo propio de cada familia va en otra tabla, con **el mismo `Id`**.

| Papel | `Documento` | Además |
|---|---|---|
| Factura, nota de crédito o de débito | Sí | `Comprobante` (cliente, totales, cuenta) y sus renglones |
| Ajuste o transferencia de stock | Sí | Solo los movimientos de `ArticuloKardex` |

El kardex, y a futuro la caja y los asientos, apuntan siempre a `Documento`, sea cual sea el origen.

#### Tipos de comprobante y numeración

| Tipo | A | B | C |
|---|---|---|---|
| Factura | 1 | 6 | 11 |
| Nota de débito | 2 | 7 | 12 |
| Nota de crédito | 3 | 8 | 13 |

Son los códigos de ARCA ya cargados en `TipoComprobante`.

- **Contado y cuenta corriente son el mismo tipo.** No existe "Factura A cuenta corriente": lo dicen la condición de
  venta y `ClienteCuentaCorrienteId`. Con dos tipos habría dos contadores y ARCA exige uno solo.
- **A, B y C sí son tipos distintos**: cada uno tiene su código de ARCA y su contador.
- **La letra la calcula el sistema**, no se elige. Para una empresa responsable inscripta: A a responsables inscriptos y
  monotributistas; B a consumidores finales y exentos. Una nota lleva la letra de su factura. Falta confirmar con el
  contador la condición de la empresa y esta regla.
- **Los tipos C se dejan cargados** (decidido el 2026-12-30): un responsable inscripto nunca los emite.
- **Numeración fiscal**: un contador por punto de venta y tipo, común a todas las sucursales y sin corte por año. La
  interna sigue siendo por prefijo de sucursal. Qué se valida y cómo arrancar desde un número que no es el 1:
  [Documentos](Documentacion/API/Modulos/Documentos.md#numeración-fiscal).

#### Cambios de esquema

Aplicados en desarrollo el 2026-12-30 con `DataBase/Cambios/2026-12-30_Etapa2_Facturacion.sql`, y scaffold corrido. Se
comparó con una base creada desde cero: esquema y semillas idénticos. Los cubre `EsquemaFacturacionTests`.

| Tabla | Cambio |
|---|---|
| `ComprobanteDetalle` | `UnidadSimbolo` congelado, `ArticuloId` opcional (renglón de concepto) y `DetalleOrigenId`: el renglón de la factura que se devuelve |
| `Comprobante` | `CondicionVentaId` admite `NULL`, para el recibo de la Etapa 3 |
| `PuntoVenta` | Tabla nueva. `Sucursal.PuntoVentaId` dice cuál usa cada una; varias pueden compartirlo ([D5](#decisiones-pendientes)). No trae semilla: hay que cargar el de la empresa |
| `AutorizacionVenta` | Tabla nueva: los códigos que genera un gerente ([D9](#decisiones-pendientes)). Un motivo por código (`LIMITE_CREDITO` con importe máximo o `DESCUENTO` con porcentaje máximo), atado a un cliente, con vencimiento e intentos fallidos. Guarda el hash, nunca el código |
| `TipoComprobante`, `SecuenciaObjeto`, `PlanFinanciacion` | Semillas de facturas y notas A, B y C, la serie `COMPROBANTE` y el plan base. Recibos y remitos siguen comentados, para su etapa |
| `Sucursal`, `Localidad` | Columna `RowVersion` |

Para el paso 2, `DataBase/Cambios/2026-12-30_Etapa2_CatalogosVenta.sql`. Aplicado en desarrollo el 2026-12-31, y scaffold
corrido. Ensayado antes contra una base de tests, con el mismo resultado que una creada desde cero.

| Tabla | Cambio |
|---|---|
| `CondicionVenta` | `Codigo` estable, `DescuentoPorcentaje` y `RowVersion`. Se quita `DiasVencimiento`: el vencimiento lo dice solo el plan |
| `MarcaTarjeta`, `PlanFinanciacion` | Columna `RowVersion` |
| `Permiso`, `GrupoPermiso` | `FINANCIACION_ALTA`, `_MODIFICAR` y `_BAJA` |

El punto de venta sigue siendo de hasta 4 dígitos (9999). ARCA admite 5 en el web service: ampliarlo solo si hiciera falta.

#### Qué hace la emisión, en orden

1. Validar todo **antes** de abrir la transacción: cliente, precios (`ResolvedorPrecios`), artículos activos, condición de venta, cuenta y autorizado.
2. Calcular importes en `Domain`, como funciones puras.
3. Emitir el `Documento` y guardar `Comprobante`, su detalle y los medios de pago.
4. Mover stock con `RegistradorStock`: solo líneas con `Articulo.ControlaStock` y si `Comprobante.AfectaStock`.
5. Si va a cuenta corriente, generar las cuotas en `ComprobanteVencimiento`.

#### Reglas que no se pueden olvidar

- Un comprobante a cuenta corriente solo se emite si su `ClienteId` es el titular o un autorizado **vigente y activo**
  de esa cuenta. Está documentada y ningún código la aplica todavía.
- `ClienteId` es quien compró; `ClienteCuentaCorrienteId`, la cuenta que responde.
- La moneda del comprobante tiene que ser la de la cuenta: nunca se suman monedas distintas.
- La lista de precios elegida tiene que ser una de las del cliente, activa: lo valida la API. Con varias listas y ninguna
  elegida, se rechaza; nunca se elige una en silencio.
- El límite de crédito se controla **bajo concurrencia**: dos ventas simultáneas no pueden superarlo juntas.
- Una nota de crédito apunta a su factura con `DocumentoOrigenId` y no puede devolver más de lo facturado, sumando todas
  las notas de crédito de esa factura.
- Cada nota de crédito va contra **una sola factura**. ARCA admite asociar varias (`CbtesAsoc` es una lista), salvo en las
  MiPyME (FCE), que exigen exactamente una factura. Con una sola se cubren los dos regímenes; para ajustar tres facturas
  se emiten tres notas.
- **Asociar no es imputar.** La asociación (`DocumentoOrigenId`) es fiscal y no cambia. La imputación (`Imputacion`)
  dice qué cuotas cancela, no se informa a ARCA y se puede anular.
- La nota de crédito de una venta a cuenta corriente usa la misma cuenta y el mismo `ClienteId` que la factura, y se
  imputa en la misma transacción a las cuotas pendientes de esa factura ([D14](#decisiones-pendientes)). Las cuotas no
  se editan. Si sobra importe porque ya estaban pagas, queda como saldo a favor para imputar a una o
  varias facturas de la misma cuenta. La asociación fiscal sigue siendo solo con la factura original.
- **Trazabilidad**: desde una nota se tiene que poder ver su factura, qué líneas devuelve, a qué cuotas se imputó, cuánto
  y quién lo hizo, y su saldo sin usar; desde una factura, sus notas y todo lo que canceló cada cuota. Nada se borra:
  una imputación se anula con motivo y usuario.
- **Qué renglón se devuelve** lo dice `ComprobanteDetalle.DetalleOrigenId`: cada renglón de la nota apunta al renglón de la
  factura. Sin eso, con el mismo artículo repetido a dos precios no se sabría cuál volvió ni cuánto queda por devolver.
- Un renglón sin artículo (`ArticuloId` vacío) es un concepto, por ejemplo un interés o un ajuste de precio: no mueve stock.
- Una nota devuelve stock o no lo devuelve, completa (`AfectaStock` es de la cabecera). Si vuelve solo una parte de la
  mercadería se hacen **dos notas** (decidido el 2026-12-30). Lo acreditado sin stock también cuenta como devuelto.
- La mercadería que vuelve fallada entra por la nota y sale con un ajuste de merma.
- Una devolución se acredita al precio facturado, con el descuento y el interés del plan que se cobraron, no al de hoy.
- La nota de crédito de una venta de contado no tiene cuotas: ver [D15](#decisiones-pendientes).
- Nota de crédito por devolución o por importe: es **el mismo tipo de comprobante** para ARCA y comparte numeración. La
  diferencia es `Comprobante.AfectaStock` (1 = devuelve stock). No crear dos tipos: `UX_TipoComprobante_CodigoARCA` lo
  impide y dos contadores romperían la correlatividad.
- Una nota de crédito va al mismo receptor que la factura y se emite dentro de los 15 días corridos del hecho que la
  origina (RG 4540).
- **Una factura emitida se anula siempre con una nota de crédito por el total**, tenga CAE o no ([D7](#decisiones-pendientes)).
  Nunca se marca anulada ni se borra: su número queda usado. `Documento.Anulado` no se usa para comprobantes fiscales.
- Descripción, precio, alícuota, unidad y cotización se congelan al emitir.
- La suma de las cuotas tiene que dar el total exacto: definir en cuál va la diferencia de redondeo.

#### Pasos de la Etapa 2

Cada paso se cierra con sus tests, el contrato aprobado y la documentación antes de empezar el siguiente.

**Paso 0 — Decisiones y esquema**

- [x] Decisiones D5 a D9, D14 y D15.
- [x] Scripts, tests del esquema, aplicación en desarrollo y scaffold.

**Paso 1 — Puntos de venta y numeración fiscal** (terminado el 2026-12-30)

- [x] Poner al día las entidades de negocio que espejan la base:
  - `Comprobante`: `CondicionVentaId` pasa a `int?`.
  - `ComprobanteDetalle`: `ArticuloId` pasa a `int?`, se agregan `UnidadSimbolo` y `DetalleOrigenId`, y deja de ser mutable.
  - `Sucursal`: `PuntoVentaId` y `RowVersion`. `Localidad`: `RowVersion`.
  - `PuntoVenta`: creada. `AutorizacionVenta` pasa al paso 4, que es cuando se usa.
- [x] ABM de puntos de venta, con los permisos `SUCURSALES_*`.
- [x] Asignar el punto de venta a cada sucursal.
- [x] `rowVersion` en la modificación y la baja de sucursales y localidades. ⚠️ Cambia el contrato.
- [x] Numeración fiscal en `EmisorDocumentos`, probada con emisiones simultáneas de varias sucursales, emisiones que se
  deshacen y contadores tocados a mano: no repite ni saltea números.
- [ ] Cargar el punto de venta de la empresa en desarrollo y asignarlo a las sucursales: no trae semilla. Si sigue uno que
  ya emitió con otro sistema, cargar antes el último número de cada tipo.

**Paso 2 — Catálogos de venta** ✅ (2026-12-31; quedan dos tareas del usuario)

Diseño acordado el 2026-12-30 ([D17](#decisiones-pendientes)):

| Condición | Cuándo se usa | Precio |
|---|---|---|
| Contado | Todo en un pago: efectivo, transferencia, débito o crédito en un pago | De lista, menos el descuento de la condición |
| Tarjeta | Cuotas con tarjeta, solas o combinadas con un pago | De lista. El interés del plan, solo sobre la parte en cuotas |
| Cuenta corriente | Cuotas propias | De lista, más el interés del plan propio según las cuotas |

- La condición dice qué venta es y qué descuento lleva; el plan, cuántas cuotas son, su interés y cuándo vencen.
- Los planes propios (`MarcaTarjetaId` vacío) y los de cada tarjeta tienen intereses independientes. Propio hay uno solo por
  cantidad de cuotas; de una tarjeta puede haber varios.
- Las cuotas propias vencen cada mes el día de la compra. Se calculan desde la fecha de la compra, no desde la cuota
  anterior: si compró un 31, en un mes corto vence el último día y en el siguiente vuelve al 31.

- [x] Script de esquema y sus tests.
- [x] Aplicarlo en desarrollo y correr el scaffold (lo hace el usuario).
- [x] Poner al día las entidades de negocio y pasarlas a `required`/`init`.
- [x] Condiciones de venta: consulta, y modificación solo del descuento. Las tres son fijas, por script.
- [x] Medios de pago: solo consulta. Es un catálogo de sistema.
- [x] Marcas de tarjeta: ABM. No se da de baja una con planes vigentes.
- [x] Planes de financiación: ABM. Después del alta solo cambian la descripción y si está activo: el pago con tarjeta
  guarda qué plan se usó, no sus cuotas. Otro interés es otro plan. Topes puestos al construirlo: 60 cuotas y coeficiente 10,
  para frenar un `15` cargado en lugar de `1.15`. Las cuotas nacen siempre mensuales: las columnas `MesesPrimerVencimiento` y
  `MesesEntreVencimientos` existen, pero la API no las pide.
- [x] Documentar los catálogos de sistema nuevos en `AGENTS.md`, los permisos en `Modulos/Seguridad.md` y el
  módulo en [Facturación](Documentacion/API/Modulos/Facturacion.md).
- [ ] Cargar el descuento de contado (hoy en 0) y los planes con interés: los carga el usuario.
- [ ] Confirmar con el contador el descuento de contado: el art. 37 inc. c de la Ley 25.065 prohíbe cobrar distinto en
  efectivo que con tarjeta en un pago. Por eso el crédito en un pago también es contado.

**Paso 3 — Factura de contado** ← *sigue acá*

- [ ] Letra, importes, medios de pago y stock.
- [ ] Aplicar el descuento de la condición de venta. Es automático: no pide el permiso de D6.
- [ ] Definir el pago con cheque: los cheques recién se cargan en Tesorería (Etapa 5).
- [ ] Permiso para cambiar el precio o dar un descuento ([D6](#decisiones-pendientes)).
- [ ] Consultar un comprobante y buscar paginado por fecha, cliente, tipo y número.
- [ ] Permisos `COMPROBANTES_VER` y `_EMITIR`, y uno aparte para emitir notas de crédito, más las opciones de menú con su pantalla.

**Paso 4 — Factura a cuenta corriente**

- [ ] Entidad de negocio `AutorizacionVenta`, espejo de su tabla.
- [ ] Cuotas, control del autorizado y límite de crédito.
- [ ] Códigos de autorización de un solo uso, para superar el límite o dar un descuento sin permiso
  ([D9](#decisiones-pendientes)). Se consumen en la misma transacción que emite la factura: si la venta falla, el código
  sigue sirviendo. Falta definir cuántos minutos duran y cuántos intentos admiten.

**Paso 5 — Notas de crédito y débito**

- [ ] Notas de crédito, por devolución y por importe, y notas de débito.
- [ ] Imputación automática de la nota de crédito a las cuotas de su factura ([D14](#decisiones-pendientes)). El resto de
  las imputaciones va en la Etapa 3.
- [ ] Anular una factura: nota de crédito por el total, en un solo paso ([D7](#decisiones-pendientes)).
- [ ] Estado de cuenta: saldo del titular y cuotas pendientes.

**Decidir antes**: nada, D5 a D9, D14 y D15 están tomadas.

### Etapa 2b — Remitos

**Objetivo**: entregar mercadería con un remito y facturarla después. Va aparte de la Etapa 2, que resuelve primero la
factura directa. El remito respalda la entrega, no la venta: la venta siempre termina en una factura.

**Cómo funciona** (decidido el 2026-12-28)

| Caso | Documentos | Qué baja el stock | Qué genera la deuda |
|---|---|---|---|
| Venta de mostrador | Factura | La factura | La factura |
| Facturado y entregado después | Factura y, si hace falta, remito | La factura. El remito **no** lo vuelve a bajar | La factura |
| Entregado y facturado después | Uno o varios remitos y después una factura | Cada remito | La factura, con `AfectaStock = 0` |

- [ ] Emitir un remito, con numeración propia.
- [ ] Consultar los remitos pendientes de facturar de un cliente.
- [ ] Facturar uno o varios remitos juntos.
- [ ] Anular un remito: devuelve el stock que bajó. No se anula si ya está facturado.

**A resolver al diseñarla**

- `Documento.DocumentoOrigenId` apunta a **un solo** documento: una factura que junta varios remitos necesita una tabla
  que los relacione, con la cantidad facturada de cada línea si se permite facturar en partes.
- Una línea de remito no se puede facturar dos veces, tampoco con dos facturas simultáneas.
- El precio: el del día del remito o el del día de la factura.
- El tipo `REMITO` ya está escrito en `TipoComprobante.sql`, comentado y con impacto `R` (resta stock). El remito que
  acompaña una factura no tiene que mover stock.
- Confirmar con el contador el formato y la numeración que exige ARCA para el remito, y el plazo para facturar lo entregado.

### Etapa 3 — Cobranza

**Objetivo**: registrar un recibo y cancelar cuotas con él.

- [ ] Emitir un recibo con uno o varios medios de pago (`ComprobanteMedioPago`).
- [ ] Imputar el recibo, o una nota de crédito, a una o varias cuotas (`Imputacion`).
- [ ] Anular una imputación con motivo: la cuota vuelve a quedar pendiente.
- [ ] Interés por mora según `TasaMora` ([D11](#decisiones-pendientes)).
- [ ] Agenda de vencimientos: cuotas vencidas y por vencer, paginada.

**Reglas que no se pueden olvidar**

- La suma imputada no puede superar el importe de la cuota ni el del recibo. **La base no lo garantiza**: hay que
  controlarlo con una escritura atómica o un bloqueo, porque dos cobros simultáneos pueden pasarse.
- Un recibo del titular puede cancelar cuotas de sus autorizados.
- Un cheque paga un solo comprobante: si cubre tres facturas, se hace un recibo y se imputa tres veces.
- Un recibo puede quedar con saldo sin imputar (pago a cuenta).

### Etapa 4 — Factura electrónica (ARCA)

**Objetivo**: obtener el CAE de cada comprobante fiscal.

Va aparte porque es una integración externa: certificados, ambiente de homologación y caídas ajenas. El dominio define
un puerto y el adaptador vive en infraestructura (por ejemplo, `DCArca`), así el caso de uso se prueba sin ARCA.

- [ ] Autenticación (WSAA) con certificado, y ticket reutilizado hasta que venza.
- [ ] Solicitud de CAE (WSFEv1) y registro de **cada intento** en `ComprobanteCAE`, incluidos los rechazos.
- [ ] Reintento de los comprobantes que quedaron sin CAE.
- [ ] Representación impresa con CAE, vencimiento y código QR.
- [ ] Pruebas completas en homologación antes de producción.

**Trampas de diseño**

- **No llamar a ARCA dentro de la transacción de la base**: un servicio lento dejaría stock y numeración bloqueados. El
  comprobante se guarda pendiente, se pide el CAE y después se registra el resultado.
- **Una respuesta perdida no es un rechazo**: si se corta la conexión, ARCA pudo haber autorizado. Antes de reintentar,
  consultar el comprobante en ARCA.
- **El número lo valida ARCA**: tiene que ser el siguiente al último autorizado de ese punto de venta y tipo.
- **Un comprobante sin CAE traba a los que siguen**: ARCA no autoriza el próximo número hasta autorizar ese. Una factura
  puede quedar un rato sin CAE si ARCA no responde: se reintenta hasta obtenerlo, en orden, y recién después se
  autoriza su nota de crédito ([D16](#decisiones-pendientes)).
- **Los requests se cortan a los 30 segundos** (`Limites:SegundosPorRequest`): contemplar una respuesta lenta.
- **El certificado y su clave son secretos**: nunca en el repo ni en el log.

**Verificar contra el manual vigente de ARCA** (no confiar en lo que dice el repo ni en este documento): códigos de
comprobante, condición de IVA del receptor (`CategoriaIVA` no tiene código de ARCA), códigos de moneda y rango de punto
de venta (el esquema acepta hasta 9999).

### Etapa 5 — Tesorería y caja

- [ ] Catálogo de bancos (de negocio: puede tener ABM).
- [ ] Alta de cheques de terceros desde el recibo y de cheques propios.
- [ ] Movimientos con `ChequeKardex`: depósito, descuento, endoso, rechazo, devolución y baja con motivo. Hoy la tabla no
      apunta a un `Documento`: hay que agregarlo para que cada uno lleve su numeración de control.
- [ ] Cartera de cheques: cuáles están en poder de la empresa y cuáles vencen pronto.
- [ ] Rechazo de un cheque: definir cómo vuelve la deuda al cliente ([D12](#decisiones-pendientes)).
- [ ] Módulo de caja (ver abajo).

El estado de un cheque sale de su historial: no se guarda en una columna. `ChequeKardexTipoMov` es un catálogo de
sistema (`Impacto` `S`/`R`). El endoso a proveedor necesita el maestro de proveedores (Etapa 6).

---

## Módulos nuevos

| Módulo | Para qué | Cuándo | Punto de partida |
|---|---|---|---|
| `BizCaja` | Apertura y cierre por sucursal y usuario, movimientos y arqueo | Etapa 5 | `Documento` ya permite apuntar con una sola FK; la semilla `CAJA` está escrita y comentada en `SecuenciaObjeto.sql` |
| `BizProveedores` | Ficha del proveedor y su cuenta corriente | Etapa 6 | Mismo patrón que `BizClientes` |
| `BizCompras` | Orden, recepción y comprobante del proveedor; costo del artículo | Etapa 6 | Decidido: `ComprobanteProveedor` es hijo de `Documento`; el número del proveedor es único por proveedor, tipo, punto de venta y número |
| Reportes | Ventas, deuda vencida, stock valorizado, libro de IVA | Etapa 7 | Solo lectura. Necesita el costo, que llega con Compras |
| `BizContabilidad` | Plan de cuentas y asientos generados desde los documentos | Etapa 7 | Semillas `ASIENTO` y `CENTRO_COSTO` escritas y comentadas |

**Dependencias propuestas** (siempre en un solo sentido, sin ciclos):

```
BizFacturacion ─► BizDocumentos, BizArticulos            (decidido)
BizFacturacion ─► BizListaPrecio, BizCuentasCorrientes   (propuesto)
BizFacturacion ─► BizTesoreria                           (propuesto: el medio de pago referencia un cheque)
BizCompras     ─► BizDocumentos, BizArticulos, BizProveedores   (propuesto)
```

`BizCuentasCorrientes` y `BizTesoreria` conocen al comprobante solo por su id: nunca referencian a `BizFacturacion`.

**Otros candidatos, sin compromiso**: presupuestos y pedidos, producción (ya existen los tipos de artículo materia prima
e insumo), conversión de unidades y balanza con peso en el código de barras.

---

## Decisiones pendientes

La columna "Sugerencia" es una propuesta técnica, no una decisión tomada. Al decidir, completar la última columna con
la fecha.

| # | Etapa | Pregunta | Sugerencia | Decisión |
|---|---|---|---|---|
| D1 | 0 | ¿Quién administra sucursales? | Permisos propios `SUCURSALES_*`: el prefijo afecta la numeración | 2026-12-28: se aplicó la sugerencia |
| D2 | 1 | ¿El precio de la lista incluye IVA? | Guardarlo **sin IVA**: el detalle ya separa neto e IVA, y se muestra con IVA donde haga falta | 2026-12-28: sin IVA |
| D3 | 1 | Si un cliente tiene varias listas, ¿cuál gana? El esquema lo permite y no define prioridad | Una sola lista por cliente y moneda | 2026-12-28: puede tener varias; al facturar se elige una de las suyas. Con una sola, se usa esa |
| D4 | 1 | ¿Qué precio paga un cliente sin lista, o un artículo que no está en su lista? | Una lista general marcada como predeterminada; si tampoco está ahí, no se vende | 2026-12-28: se aceptó la sugerencia, con una predeterminada **por moneda** |
| D5 | 2 | ¿Cómo se asignan los puntos de venta? | Tabla `PuntoVenta` y, en cada `Sucursal`, cuál usa. Varias sucursales pueden compartir uno: hoy toda la empresa factura con el mismo. Confirmar con el contador si ARCA lo admite con domicilios distintos | 2026-12-30: se aceptó la sugerencia |
| D6 | 2 | ¿Se puede cambiar el precio o dar un descuento al vender? | Sí, con un permiso propio | 2026-12-30: con permiso propio. Sin el permiso se rechaza, salvo con un código de autorización (ver D9) |
| D7 | 2 | ¿Cómo se anula una venta? | Con CAE, siempre por nota de crédito. Sin CAE, anulación que devuelve el stock | 2026-12-30: **siempre con una nota de crédito**, tenga CAE o no. Reemplaza a la anulación simple que se había aceptado antes. La nota puede ser por devolución (vuelve el stock) o solo por importe |
| D8 | 2 | ¿Una venta mueve envases? Hoy `Envase` y `Articulo` no están relacionados, y se separaron a propósito | Mantenerlos separados: la pantalla carga el movimiento de envases junto a la venta | 2026-12-30: separados. A futuro, el préstamo se tiene que poder cargar fácil desde la misma pantalla de venta |
| D9 | 2 | ¿Qué pasa al superar el límite de crédito? | Rechazar, con un permiso para autorizar la excepción | 2026-12-30: se rechaza, y la excepción se autoriza con un código de un solo uso que genera un gerente. El mismo mecanismo sirve para los descuentos |
| D10 | 2 | ¿Hace falta vender sin comprobante fiscal, por ejemplo con remito? | Definirlo antes de la numeración: cambia qué series se usan | 2026-12-28: hay remitos, con numeración propia, pero respaldan la entrega: la venta siempre se factura. Ver [Etapa 2b](#etapa-2b--remitos) |
| D11 | 3 | ¿La mora se cobra con una nota de débito o solo se informa? | Nota de débito al cobrar | |
| D12 | 5 | Al rechazarse un cheque, ¿cómo vuelve la deuda? | Nota de débito al cliente; no se anula el recibo original | |
| D13 | — | ¿El stock negativo sigue prohibido? Se definió así "por ahora" | Mantenerlo | |
| D14 | 2 | ¿A qué cuotas de la factura se imputa una nota de crédito? | Primero las vencidas y después desde la última hacia atrás: se acorta el plan y el cliente sigue pagando la próxima cuota | 2026-12-30: se aceptó la sugerencia |
| D15 | 2 | En una venta de contado, ¿la nota de crédito devuelve el dinero o deja saldo a favor? | Devolver el dinero, con el medio de pago registrado en la nota. Saldo a favor solo si el cliente tiene cuenta corriente | 2026-12-30: se aceptó la sugerencia. Sin cuenta corriente nunca hay saldo a favor: se devuelve el importe |
| D16 | 4 | Con ARCA en uso, ¿qué pasa con un comprobante numerado que se quiere anular antes de tener su CAE? Anularlo deja un hueco en la numeración fiscal | Pedir igual su CAE y corregirlo con una nota de crédito. La anulación simple de D7 queda solo hasta que llegue la Etapa 4 | 2026-12-30: se pide igual su CAE y se corrige con una nota de crédito. La anulación simple no existe en ninguna etapa |
| D17 | 2 | ¿Cómo cambia el precio según la forma de pago? | Un porcentaje de descuento en la condición de venta. Alternativas: una lista de precios por condición, o un porcentaje por medio de pago | 2026-12-30: se aceptó la sugerencia. El porcentaje es igual para todos los artículos y clientes, y se cambia desde la API |

### Ya decidido, no volver a discutir

| Tema | Decisión |
|---|---|
| Documentos | `Documento` es la cabecera común y cada familia, una tabla hija con el mismo `Id` |
| Prefijo de numeración | Uno por sucursal, compartido por todos los tipos y nunca reutilizado |
| Series | Se crean solas: nadie las configura a mano |
| Numeración de control | **Todo movimiento del sistema** lleva la suya, con un `Documento` emitido por `EmisorDocumentos`. Hoy la tienen los ajustes y las transferencias de stock; faltan los de envases (ver [Deuda](#deuda-conocida)). Los módulos nuevos nacen con ella |
| Transferencias | Inmediatas, dos documentos (`TRS` y `TRE`), sin mercadería en tránsito |
| Permisos | Separados del menú. No viajan en el token: se leen en cada request |
| Renovación de sesión | Estricta, sin ventana de gracia |
| Foto de perfil | Descartada |
| Contado y cuenta corriente | Un solo tipo de comprobante. Se diferencian por la condición de venta y la cuenta, no por el tipo |
| Anular una factura | Siempre con nota de crédito, tenga CAE o no |
| Precio según cómo se paga | Un porcentaje de descuento en la condición de venta, no listas de precio aparte |
| Vencimiento de las cuotas | Lo dice solo el plan: cada mes, el día de la compra |
| Letra del comprobante | La calcula el sistema; una nota lleva la de su factura |
| Devolución parcial de mercadería | Dos notas de crédito: una que devuelve stock y otra por importe |

---

## Deuda conocida

| Deuda | Dónde | Cuándo resolverla |
|---|---|---|
| La baja controla que no haya stock o clientes asociados antes de escribir, sin bloqueo: si justo entre medio se asocia uno, la baja pasa igual | Baja de sucursal, punto de venta, artículo, envase y lista de precios | Si se ve en el uso: es una ventana de milisegundos |
| El prefijo de una sucursal puede cambiarse en el instante en que emite su primer documento. No repite números: ese prefijo ya no lo puede tomar otra | `UpdateSucursalUseCase` | Menor |
| Los movimientos de envases no tienen numeración de control: `EnvaseKardex` no apunta a un `Documento` | `EnvaseKardex.sql`, `AddMovimientoEnvaseKardexUseCase` | No entró en el cambio de esquema de la Etapa 2: primero hay que definir qué pasa con los movimientos ya cargados |
| Consultas sin tope | `EnvaseRepository.GetAllAsync`, `EnvaseKardexRepository.GetAllMovimientosKardexAsync` y `GetByClienteAsync` | Antes de producción |
| No hay cómo anular un ajuste ni una transferencia | `BizArticulos` | Decidido: documento inverso. Conviene junto con las notas de crédito (paso 5 de la Etapa 2) |
| Entidades mutables (`= null!`) | `Biz*/Entities` | Al escribir la lógica de cada módulo |
| Una IPv4 puede quedar en la bitácora como `::ffff:1.2.3.4` | `UsuarioEventoSeguridad` | Menor |
| No hay integración continua | El repo no tiene pipeline | Cuando haya un servidor o más de un desarrollador |

---

## Trampas al retomar

- **La base manda**: es DB-first, sin migraciones. Se edita el script, se aplica a la base, se corre el scaffold y se
  actualiza la entidad espejo (`AGENTS.md` §8). Un script cambiado no toca la base de desarrollo por sí solo.
- **Los tests simulan la deuda por SQL**: `PruebaIntegracion.AgregarDeudaAsync` arma una factura B del punto de venta 1.
- **Un cambio de esquema lleva dos scripts**: el de la tabla (`DataBase/Tablas`) y el que actualiza una base existente
  (`DataBase/Cambios`).
- **Un permiso nuevo toca cinco lugares**: `Permiso.sql`, volver a correr la semilla de `GrupoPermiso.sql`,
  `CodigosPermiso`, la tabla de `AutorizacionEndpointsTests` y, si hay pantalla, `Opcion.sql`.
- **Mover stock de varias sucursales** se hace siempre en orden de `SucursalId`: si no, hay deadlocks.
- **Un contrato cambiado rompe al cliente en silencio**: aprobar la foto del contrato y anotarlo con ⚠️ en el Changelog.
- **Los tests borran datos**: solo aceptan bases terminadas en `_Tests`.

Las demás están en `AGENTS.md` §9.

---

## Antes de producción

- [ ] Etapas 0 a 4 terminadas.
- [ ] Servidor con el runtime .NET 10.0.16 o posterior.
- [ ] MFA (TOTP) para quien tenga `USUARIOS_ADMINISTRAR`. Decidido, sin empezar.
- [ ] Secretos por variable de entorno: `ConnectionStrings__DefaultConnection` y `Autenticacion__ClaveFirma`.
- [ ] HTTPS con certificado válido y, si hay un proxy en otra máquina, su IP en `Proxies__Confiables__0`.
- [ ] Primer administrador creado con `crear-admin`.
- [ ] Usuario de SQL Server con los permisos mínimos, no `sa`.
- [ ] Copias de seguridad automáticas de la base, con una **restauración probada**.
- [ ] Monitoreo sobre `GET /health`.
- [ ] Sin paquetes vulnerables:
      `dotnet list Source/ApiWeb/ApiWeb/ApiWeb.csproj package --vulnerable --include-transitive`.
- [ ] Consultas sin tope paginadas.
- [ ] Procedimiento escrito para aplicar scripts SQL en una base **con datos**: los de `DataBase/Tablas` crean desde cero.

---

## Lista de cierre de cada etapa

- [ ] Decisiones de la etapa anotadas en este documento.
- [ ] Compila con 0 errores y sin warnings nuevos.
- [ ] Reglas nuevas con tests que se vieron fallar, y suite completa en verde.
- [ ] Operaciones simultáneas probadas donde haya stock, numeración, límites o imputaciones.
- [ ] Contrato aprobado y Changelog actualizado.
- [ ] `Documentacion/API/Modulos/<Módulo>.md` creado o actualizado, y su fila en el mapa de módulos.
- [ ] Códigos de error nuevos en `06_Codigos_de_error.md`.
- [ ] Semillas de permisos y menú aplicadas en desarrollo.

---

## Historial

Lo más nuevo arriba. Una fila por tanda de trabajo: qué quedó hecho, no cómo.

| Fecha | Qué se hizo | Commit |
|---|---|---|
| 2026-12-31 | **Etapa 2, paso 2**: script aplicado y scaffold corrido; proyecto `DCFacturacion`; endpoints de condiciones de venta, medios de pago, marcas de tarjeta y planes de financiación (14 nuevos); códigos `FAC_*` | Sin commitear |
| 2026-12-30 | **Etapa 2, paso 2**: diseño de los catálogos de venta (D17) y script de esquema con sus tests | Sin commitear |
| 2026-12-30 | **Etapa 2, paso 1**: ABM de puntos de venta y asignación a sucursales; numeración fiscal; `rowVersion` en sucursales y localidades (cambia el contrato); entidades de Facturación al día. Decisiones D7 y D16: una factura se anula siempre con nota de crédito | Sin commitear |
| 2026-12-30 | **Etapa 2, paso 0**: decisiones D5 a D9, D14 y D15; tablas `PuntoVenta` y `AutorizacionVenta`; cambios en `Comprobante`, `ComprobanteDetalle`, `Sucursal` y `Localidad`; tipos de comprobante A, B y C; 19 tests del esquema. Script aplicado en desarrollo y scaffold corrido. Revisión de `AGENTS.md` | Sin commitear |
| 2026-12-28 | **Etapas 0 y 1**: catálogos, ABM de sucursales y localidades, y listas de precio | `b55f49a` |
| 2026-12-08 | Seguridad: sesiones, permisos por endpoint y documentación de la API | `349a72c` |
| 2026-12-05 | Artículos y usuarios | `a1affa1` |
| 2026-11-30 | Cuentas corrientes y autorizados, estándar REST y suite de tests | `fdbcff4` |

## Cómo mantener este documento

- Al cerrar una tanda de trabajo, sumar su fila al [Historial](#historial) y mover la marca *sigue acá*.
- Al terminar algo, marcar su casilla y actualizar [Estado actual](#estado-actual), en el mismo cambio que el código.
- Al tomar una decisión, completarla en la tabla. Si es una regla permanente, va también a `AGENTS.md`.
- Lo que ya funciona se explica en `Documentacion/API`: acá solo se enlaza.
- Actualizar la fecha y el commit del encabezado cuando se vuelva a verificar contra el código.
