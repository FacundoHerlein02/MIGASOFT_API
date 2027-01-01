# Hoja de ruta — MIGASOFT

Qué está hecho, qué falta, en qué orden conviene seguir y qué hay que decidir antes de cada etapa. Es el punto de
partida para retomar el desarrollo: las reglas de código están en [AGENTS.md](AGENTS.md) y cómo funciona lo que ya
existe, en [Documentacion/API](Documentacion/API/README.md).

> **Verificado contra el código el 2027-01-01** (sobre el commit `4ce4f94`, con la parte 4a de la
> Etapa 2 sin commitear): compila con 0 errores y 0 advertencias, 1230 tests en verde (477 de unidad, 711 de integración y 42 de
> arquitectura) y 114 endpoints.
> Este documento cubre solo la API.

## Resumen

- **La base está terminada**: seguridad, clientes, cuentas corrientes, artículos, stock, envases, numeración y
  listas de precio.
- **Ya se vende** de contado, con tarjeta y a cuenta corriente. Faltan las notas de crédito, los recibos y la tesorería.
- **En curso**: la [Etapa 2](#etapa-2--facturación-sin-arca), con los pasos 0 a 3b y la parte 4a terminados.
- **Próximo paso**: la parte 4b del [paso 4 de la Etapa 2](#pasos-de-la-etapa-2), los códigos del gerente. Diseño cerrado y esquema
  aplicado: falta el código.
- **Antes de la primera venta** hay que [cargar los datos](#datos-a-cargar-antes-de-vender): la base de desarrollo no tiene sucursales ni
  consumidor final. No frena el desarrollo.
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
| Cuentas corrientes | 🟡 Parcial | ABM de cuentas y autorizados, deuda y disponible de la cuenta, deuda de cada autorizado, compras en cuotas con control e historial del límite de crédito | Consultar el historial del límite, estado de cuenta, imputaciones y mora (Etapas 2 y 3) |
| Artículos y stock | ✅ Completo | ABM con códigos de barras, stock por sucursal, kardex, ajustes, transferencias | Anular un ajuste o una transferencia (ver [Deuda](#deuda-conocida)) |
| Documentos | ✅ Completo | Numeración interna con prefijo de sucursal y fiscal con punto de venta | — |
| Envases | ✅ Completo | ABM, stock, movimientos y deuda de envases | Paginar tres consultas y numeración de control en los movimientos (ver [Deuda](#deuda-conocida)) |
| Impuestos | ✅ Completo | Lectura de alícuotas y de las 11 categorías de IVA de ARCA, con datos iniciales | Códigos de ARCA de las alícuotas (Etapa 4) |
| Catálogos | ✅ Completo | Lectura de monedas y provincias; ABM de sucursales, puntos de venta y localidades | — |
| Listas de precio | ✅ Completo | ABM, precios por lote, listas de cada cliente y qué precio paga | Opción de menú (con su pantalla) |
| Facturación | 🟡 Parcial | Factura de contado, con tarjeta y a cuenta corriente, consulta y búsqueda de comprobantes, y los catálogos con los que se cobra | Códigos del gerente y notas (Etapa 2), CAE (Etapa 4) |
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

**Estado al 2026-12-31**: ya se emiten facturas de contado y con tarjeta. Faltan la cuenta corriente y las notas: ver los [pasos](#pasos-de-la-etapa-2).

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

Para el paso 3, `DataBase/Cambios/2026-12-31_Etapa2_FacturaContado.sql`. Aplicado en desarrollo el
2026-12-31, y scaffold corrido. No se aplica si ya hay comprobantes cargados.

| Tabla | Cambio |
|---|---|
| `TipoTributo` | Nueva, con 11 tipos cargados. Catálogo de sistema |
| `DocumentoTributo` | Nueva: tributos de cada documento, por tipo y provincia |
| `Comprobante` | `NetoGravado`, `NoGravado`, `Exento`, `OtrosTributos` y `ClaveEmision` (contra el doble envío). Se quita `PercepcionIIBB`. La base controla que los importes den el total |
| `ComprobanteDetalle` | `TratamientoIVA`: `G` gravado, `E` exento, `N` no gravado. Lo exento y lo no gravado no llevan IVA |
| `Articulo` | `TratamientoIVA`. Los existentes quedan gravados |
| `Cliente` | `EsConsumidorFinal`: uno solo |
| `Permiso`, `GrupoPermiso` | `COMPROBANTES_VER`, `_EMITIR` y `_CAMBIAR_PRECIO` |

Para el paso 4, `DataBase/Cambios/2027-01-01_Etapa2_CuentaCorriente.sql`. Aplicado en desarrollo el 2027-01-01, y scaffold corrido. Ensayado el 2027-01-01
contra una base de tests con renglones cargados: el esquema queda igual al de una base creada desde cero.

| Tabla | Cambio |
|---|---|
| `ComprobanteDetalle` | `TipoRenglon`: `A` artículo, `I` interés, `C` otro concepto. Los renglones ya emitidos quedan marcados |
| `AutorizacionVenta` | De qué cuenta es (solo `LIMITE_CREDITO`), cuánto se usó, y quién y cuándo la anuló |
| `ClienteCuentaCorrienteLimiteCambio` | Nueva: cada cambio del límite de crédito, con el anterior, el nuevo, quién y cuándo |
| `Permiso`, `GrupoPermiso` | `COMPROBANTES_AUTORIZAR` |

El punto de venta sigue siendo de hasta 4 dígitos (9999). ARCA admite 5 en el web service: ampliarlo solo si hiciera falta.

#### Qué hace la emisión, en orden

1. Validar todo **antes** de abrir la transacción: cliente, precios (`ResolvedorPrecios`), artículos activos, condición de venta, cuenta y autorizado.
2. Calcular importes en `Domain`, como funciones puras.
3. Emitir el `Documento` y guardar `Comprobante`, su detalle y los medios de pago.
4. Mover stock con `RegistradorStock`: solo líneas con `Articulo.ControlaStock` y si `Comprobante.AfectaStock`.
5. Si va a cuenta corriente, generar las cuotas en `ComprobanteVencimiento`.

#### Impuestos del comprobante

Investigado el 2026-12-31. Hasta el paso 2, `Comprobante` tenía un solo IVA y una sola `PercepcionIIBB`: no alcanzaba para informar a
ARCA ni para separar percepciones de varias provincias. Diseño aprobado el 2026-12-31 ([D19](#decisiones-pendientes)): la API ya
lo usa, salvo los tributos: los devuelve, pero todavía nada los carga.

**Qué exige ARCA**: el total es la suma de cinco importes. El IVA va detallado por alícuota y los otros tributos, uno por
uno, con base, alícuota e importe. La suma de cada detalle tiene que coincidir con su total.

| Importe | Campo de ARCA | Antes | Ahora en `Comprobante` |
|---|---|---|---|
| Neto gravado | `ImpNeto` | Mezclado en `SubTotal` | `NetoGravado` |
| No gravado | `ImpTotConc` | No está | `NoGravado` |
| Exento | `ImpOpEx` | No está | `Exento` |
| IVA | `ImpIVA` | `IVA` | `IVA`. Por alícuota se obtiene agrupando los renglones |
| Otros tributos | `ImpTrib` | Solo `PercepcionIIBB` | `OtrosTributos` (todos menos el IVA), con su detalle en `DocumentoTributo`. Se quita `PercepcionIIBB` |

**Tablas**

| Tabla | Cambio |
|---|---|
| `DocumentoTributo` | Nueva, colgada de `Documento`: la comparten ventas y, a futuro, compras. Una fila por tributo y jurisdicción: tipo, provincia (`NULL` si es nacional), descripción, base, alícuota e importe, congelados al emitir |
| `TipoTributo` | Nueva, catálogo de sistema con las clases de impuesto, sin porcentajes ni provincias. El IVA no va: ya tiene `AlicuotaIVA`. Columnas: código propio, descripción, código de ARCA y si exige provincia |
| `Articulo`, `ComprobanteDetalle` | Si es gravado, exento o no gravado. Exento no es lo mismo que IVA 0 %: van en campos distintos |

- **No hay tabla de IVA por alícuota** (se descartó `ComprobanteIVA`): `ComprobanteDetalle` ya congela alícuota, neto e IVA, y
  repetirlo serían dos fuentes para el mismo dato. ARCA lo pide totalizado por alícuota: sale de agrupar los renglones.
- **Redondeo**: el IVA se calcula sobre el total de cada alícuota y los centavos de diferencia se reparten entre sus renglones.
  Con 10 renglones de $10,02 al 21 %, redondear uno por uno da $21,00 y lo correcto es $21,04.
- **Compras (a futuro)**: comparten `TipoTributo`, `AlicuotaIVA` y `DocumentoTributo`; tienen cabecera y detalle propios. Ahí sí va
  una tabla de IVA por alícuota: se copia de la factura en papel del proveedor, que puede cargarse sin renglones.
- **El padrón da el porcentaje, no el importe**: se congelan base, alícuota e importe, y la factura no cambia cuando el padrón se
  renueva. El de ARBA cubre solo la provincia de Buenos Aires.
- **El total de cada impuesto se obtiene sumando `DocumentoTributo` por tipo**, y la API lo devuelve ya sumado. No hay una
  columna por impuesto: uno nuevo es una fila de catálogo, no un cambio de esquema.
- Ejemplo, neto $100.000 con percepciones de dos provincias (alícuotas inventadas): IVA 21 % $21.000, IIBB Buenos Aires
  3 % $3.000, IIBB Santa Fe 2 % $2.000. Percepción de IIBB: $5.000. Total: $126.000.
- Una nota de crédito revierte también los tributos de su factura.

**Tipos de tributo.** Códigos tomados de un resumen de las consultas frecuentes de ARCA, no de la lista oficial: confirmarlos
con `FEParamGetTiposTributos` antes de la Etapa 4.

| Código | Tributo | Código | Tributo |
|---|---|---|---|
| 1 | Impuestos nacionales | 6 | Percepción de IVA |
| 2 | Impuestos provinciales | 7 | Percepción de IIBB |
| 3 | Impuestos municipales | 8 | Percepción municipal |
| 4 | Impuestos internos | 9 | Otras percepciones |
| 5 | Ingresos brutos | 13 / 99 | Percepción de IVA a no categorizados / Otros |

**Consultar una venta**: `GET MIGASOFT/comprobantes/{id}` devuelve cabecera, renglones, pagos, el IVA por alícuota y los tributos
agrupados por tipo, cada uno con su total y su desglose por provincia. El repositorio lee cada tabla hija por separado: un
solo `JOIN` de todas multiplicaría las filas y los importes. La búsqueda devuelve solo los totales.

**Controles**: `SubTotal` − `Descuento` = gravado + no gravado + exento, y con IVA y tributos da `Total` (`CHECK` en la base). Que
cada detalle sume su total lo valida el dominio. Mientras no se calculen percepciones, `DocumentoTributo` queda vacía,
`OtrosTributos` en 0, y el request de la venta no acepta tributos cargados a mano.

**Guardar no es calcular.** Las tablas van en el paso 3. El cálculo automático va aparte y solo si la empresa es agente de
percepción ([D20](#decisiones-pendientes)): necesita en qué provincias lo es, y la alícuota de cada cliente, que en varias
sale de un padrón que se renueva. Las retenciones no van en la factura: aparecen al cobrar (Etapa 3).

**Factura B**: tiene que mostrar "IVA Contenido" y "Otros Impuestos Nacionales Indirectos" (Ley 27.743, RG 5614/2024).

**Para el contador**: si la empresa es agente de percepción y dónde; si algún artículo es exento, no gravado o lleva impuestos
internos o a los combustibles; IVA del interés de la tarjeta; alícuota de las garrafas.

**Fuentes**: [manual WSFEv1 de ARCA](https://www.arca.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG.pdf)
(v4.8, diciembre de 2026) y [RG 5614/2024](https://www.argentina.gob.ar/normativa/nacional/norma-407183/texto).

#### Venta a consumidor final

- Un cliente fijo "Consumidor Final", con el CUIT de la empresa, para quien no da sus datos (decidido el 2026-12-31,
  [D18](#decisiones-pendientes)).
- **Uno por sucursal o compartido**, lo elige quien usa el sistema: cada sucursal dice cuál usa en `Sucursal.ClienteConsumidorFinalId`.
  Una venta sin cliente va a ese ([D22](#decisiones-pendientes)).
- **Ese CUIT es solo interno.** ARCA rechaza un receptor con el mismo documento que el emisor (error 10069). Al emitir se
  informa como "sin identificar": `ReceptorDocTipo` 99 y número 0.
- Desde $10.000.000 inclusive se piden nombre y DNI: quedan en los campos `Receptor*` de la factura, sin crear un cliente.
  El monto va en configuración, porque cambia por resolución (RG 5700/2025, mantenido por la RG 5866/2026).
- La API lo reconoce por `Cliente.EsConsumidorFinal`, que se marca en el alta o la modificación del cliente. Puede haber varios, y el
  CUIT se repite solo entre ellos. No trae semilla, porque lleva el CUIT de la empresa. Nunca tiene cuenta corriente.
- **No confundir con la categoría de IVA.** Una persona con su propio CUIT también puede ser de categoría Consumidor Final. La
  columna solo marca al cliente fijo de quien no da sus datos.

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
  Todavía no está pedido en ARCA (2026-12-31). No frena el desarrollo: se prueba con uno de ejemplo y, al tener el real, se da
  de alta y se asigna a las sucursales. No emitir facturas reales hasta entonces.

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

**Paso 3 — Factura de contado** ✅

- [x] Decisiones D18 a D20, script de esquema y sus tests.
- [x] Aplicar el script en desarrollo y correr el scaffold (lo hace el usuario).
- [x] Poner al día las entidades: `Comprobante`, `ComprobanteDetalle`, `Articulo`, `Cliente`, y crear `TipoTributo` (`BizImpuestos`)
  y `DocumentoTributo` (`BizDocumentos`).
- [x] `TratamientoIVA` en el ABM de artículos. Exento o no gravado exige la alícuota 0 %.
- [x] Los pagos tienen que sumar el total exacto. Si no, se rechaza: así salta también un precio que cambió mientras se cargaba.
- [x] El interés de la tarjeta va en un renglón de concepto, solo sobre lo que se paga en cuotas.
- [ ] Confirmar con el contador el IVA del interés. Hoy sigue la alícuota de lo que se financia.
- [x] `ClaveEmision`: el mismo pedido dos veces emite una sola factura. Probado con seis pedidos simultáneos. Si con la misma clave cambia algo de lo
  cargado (precio, comprador, pagos), se rechaza.
- [x] Cliente "Consumidor Final" y datos del receptor desde $10.000.000 (D18).
- [x] Letra, importes, medios de pago y stock.
- [x] Aplicar el descuento de la condición de venta. Es automático: no pide el permiso de D6.
- [x] Rechazar el pago con cheque hasta la Etapa 5 (Tesorería): todavía no hay dónde registrarlo.
- [x] Permiso para cambiar el precio o dar un descuento ([D6](#decisiones-pendientes)).
- [x] Consultar un comprobante y buscar paginado por fecha, cliente, tipo y número.
- [x] Pedir los permisos `COMPROBANTES_*` en los endpoints. El de notas de crédito va en el paso 5. Las opciones de menú, con su
  pantalla.
- [ ] Cargar el cliente "Consumidor Final" con `esConsumidorFinal` y asignarlo a las sucursales (lo hace el usuario, ver
  [Datos a cargar antes de vender](#datos-a-cargar-antes-de-vender)). El alta de clientes exige fecha de
  nacimiento también acá: por ahora se carga cualquiera.

Decisiones tomadas al construirlo:

- El importe de cada pago se manda sin el interés: lo agrega la API. Si no suma justo, el error dice el total correcto. A futuro
  puede convenir un endpoint que calcule la venta antes de emitirla.
- **Solo pesos**: falta definir de dónde sale la cotización para facturar en otra moneda.
- Un pedido repetido devuelve la factura aunque haya cambiado el precio. No compara importes: sí usuario, sucursal, cliente,
  condición, artículos y pagos.

**Paso 3b — Categorías de IVA de ARCA y consumidor final por sucursal** ([D21 y D22](#decisiones-pendientes))

`CategoriaIVA` tenía cuatro filas (RI, MO, EX, CF), sin el código de ARCA. ARCA define once y desde la RG 5616 exige informar la
del receptor en cada comprobante (`CondicionIVAReceptorId`; si falta o no corresponde a la letra, rechaza):

| Código ARCA | Condición | Código propio | Factura |
|---|---|---|---|
| 1 | IVA Responsable Inscripto | RI | A |
| 4 | IVA Sujeto Exento | EX | B |
| 5 | Consumidor Final | CF | B |
| 6 | Responsable Monotributo | MO | A |
| 7 | Sujeto No Categorizado | NC | B |
| 8 | Proveedor del Exterior | PE | B |
| 9 | Cliente del Exterior | CE | B |
| 10 | IVA Liberado – Ley N° 19.640 | IL | B |
| 13 | Monotributista Social | MS | A |
| 15 | IVA No Alcanzado | NA | B |
| 16 | Monotributo Trabajador Independiente Promovido | MP | A |

La letra es la que admite ARCA cuando el emisor es responsable inscripto. Fuente: última tabla del
[manual WSFEv1](https://www.arca.gob.ar/ws/documentacion/manuales/manual-desarrollador-ARCA-COMPG.pdf).

- [x] `CategoriaIVA`: columnas `CodigoArca` (única) y `LetraFactura` (A o B), y las siete filas que faltan. Las cuatro actuales
  conservan su `Id`: los clientes no cambian.
- [x] La letra sale de `LetraFactura` y no de un `switch` en `ReglasFactura`: sumar una categoría es una fila.
- [x] `Comprobante.ReceptorCategoriaIVAId`: la categoría del cliente **congelada al emitir**. Si un monotributista pasa a responsable
  inscripto, su factura vieja sigue mostrando la condición de entonces.
- [x] Consumidor final por sucursal: `Sucursal.ClienteConsumidorFinalId`. El nombre `EsConsumidorFinal` queda como está.
- [x] Tests, documentación y script en `DataBase/Tablas` y `DataBase/Cambios/2026-12-31_Etapa2_CategoriasIVA.sql`.
- [x] Correr el script y el scaffold en desarrollo. Comprobado el 2026-12-31: el esquema quedó igual al de una base creada desde cero.

| Caso | Qué pasa |
|---|---|
| Centro y Norte comparten | Las dos apuntan al mismo cliente. Lo vendido se separa igual por la sucursal de la factura |
| Cada una con el suyo | Dos clientes con distinto código y el mismo CUIT |
| La venta no trae cliente | Va al de la sucursal. Si no tiene ninguno, se rechaza: solo puede venderles a clientes registrados |
| Se vende en Norte con el de Centro | Se rechaza: mezclaría las ventas |
| Se quiere dar de baja, desactivar o desmarcar uno en uso | Se rechaza hasta asignarle otro a la sucursal |
| La sucursal cambia de consumidor final | Las facturas ya emitidas conservan el suyo |

El script asigna a todas las sucursales el consumidor final que ya estuviera cargado y activo, y completa la categoría de las facturas ya
emitidas con la que el cliente tiene hoy.

La consulta de la constancia de ARCA por CUIT va en la [Etapa 4](#etapa-4--factura-electrónica-arca): necesita el certificado.

**Paso 4 — Factura a cuenta corriente**

Diseño acordado el 2027-01-01 ([D23 a D26](#decisiones-pendientes)). Ejemplo: venta de $121.000, anticipo de $21.000 y $100.000 en 3
cuotas al 10 %. La factura es de $131.000 y la deuda de $110.000: dos cuotas de $36.666,66 y una de $36.666,68.

*Esquema*

- [x] Script de la tabla y de cambios, con sus tests, y ensayo en una base de tests.
- [x] Aplicarlo en desarrollo y correr el scaffold (lo hace el usuario). Comprobado el 2027-01-01: el código generado trae los cambios y compila.

*Parte 4a — La venta* (terminada el 2027-01-01)

- [x] Poner al día las entidades: `ComprobanteDetalle.TipoRenglon`, y crear la del historial del límite. El interés de la tarjeta se
  graba como `I`.
- [x] Compra el titular o un autorizado vigente y activo, con la cuenta activa. La cuenta se manda siempre: nunca se elige en silencio.
- [x] Anticipo opcional (`ComprobanteMedioPago`) y el resto en cuotas (`ComprobanteVencimiento`). Anticipo más financiado da el total
  justo. El interés sale del plan propio según las cuotas y va en su renglón.
- [x] Vencimiento de cada cuota el mismo día de cada mes, contado desde la fecha de la factura. Los centavos van en la última.
- [x] Límite contra **toda** la deuda de la cuenta (titular, autorizados e intereses). Sin límite cargado, no se controla. El error dice
  por cuánto se pasa.
- [x] Bloquear la cuenta antes de tomar el número: dos ventas simultáneas no superan el límite entre las dos, y la cuenta o el
  autorizado no se dan de baja mientras se emite.
- [x] `ClaveEmision` compara también la cuenta, las cuotas y lo financiado.
- [x] Registrar cada cambio del límite, desde el ABM de la cuenta y desde la modificación del cliente, en la misma transacción.
- [x] Consulta de la cuenta con su deuda y su disponible.

Cómo quedó:

- La venta lleva un objeto `cuentaCorriente` con la cuenta, el importe a financiar sin interés y las cuotas. Cambia el contrato, solo suma.
- Una venta en curso tiene la cuenta bloqueada: la baja de la cuenta, del autorizado o del cliente la esperan y recién después miran la deuda.
- Un titular inactivo no frena a sus autorizados: lo que corta las compras es desactivar la cuenta.
- El historial del límite se guarda, pero todavía no tiene endpoint para consultarlo.

*Parte 4b — Los códigos del gerente* ← *sigue acá*

- [ ] Entidad `AutorizacionVenta`, permiso `COMPROBANTES_AUTORIZAR` y endpoints para generar, consultar y anular.
- [ ] Código de 6 números que se muestra una sola vez. Se guarda el hash con una clave del servidor: 6 números se adivinan
  probando si alguien accede a la base.
- [ ] Sirve para un cliente, un motivo, un tope y, si es por el límite, una cuenta. Vence a los 30 minutos o a los 5 intentos fallidos,
  configurable. La observación es opcional.
- [ ] Se consume en la misma transacción que emite: si la venta falla por otra causa, sigue sirviendo. El intento fallido, en cambio, se
  guarda aunque la venta se rechace.
- [ ] Bajar el precio a mano cuenta como descuento contra el de lista. Una venta con las dos excepciones lleva dos códigos.

**Paso 5 — Notas de crédito y débito**

- [ ] Notas de crédito, por devolución y por importe, y notas de débito.
- [ ] Imputación automática de la nota de crédito a las cuotas de su factura ([D14](#decisiones-pendientes)). El resto de
  las imputaciones va en la Etapa 3.
- [ ] Anular una factura: nota de crédito por el total, en un solo paso ([D7](#decisiones-pendientes)).
- [ ] Estado de cuenta: saldo del titular y cuotas pendientes.
- [ ] Definir cómo se registra el interés que devuelve una nota: va en proporción a lo devuelto, y hoy `DetalleOrigenId` solo admite
  renglones con artículo.

**Decidir antes**: nada, D5 a D9, D14, D15 y D17 a D26 están tomadas.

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
- [ ] Sumar **Polly** para el tope de tiempo, los reintentos y el corte ante una caída de ARCA (regla en `AGENTS.md` §6). Es el primer servicio
  externo: hasta acá la API no tiene a quién reintentarle.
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
comprobante, códigos de moneda, rango de punto de venta (el esquema acepta hasta 9999) y tipo de documento del receptor (hoy todo
cliente con datos sale como CUIT, 80; ARCA tiene aparte el 86, CUIL). La condición de IVA ya está verificada: ver el paso 3b.

**Consulta de la constancia de inscripción** (`ws_sr_constancia_inscripcion`, método `getPersona_v2`): con el CUIT, completar la
razón social, el domicilio y la categoría de IVA del cliente.

- ARCA **no devuelve la condición de IVA como un dato**: se deduce. Con `datosMonotributo` (impuesto 20) es monotributo; con el
  impuesto 30 activo en `datosRegimenGeneral`, responsable inscripto. Falta verificar cómo distinguir exento, no alcanzado y
  monotributo social, con CUIT de prueba: el manual no trae esa tabla.
- **Sugiere, no decide**: si la constancia viene con errores o no alcanza para deducir, la categoría la elige quien carga el cliente.
- Si ARCA no responde, el cliente se carga a mano: el alta nunca depende del servicio.
- Usa el mismo certificado que la factura electrónica, con su propia autorización.
- Fuente: [manual v3.4](https://www.arca.gob.ar/ws/WSCI/manual-ws-sr-ws-constancia-inscripcion-v3.4.pdf).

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
| D18 | 2 | ¿Cómo se le vende a quien no da sus datos? | Un cliente fijo "Consumidor Final" | 2026-12-31: cliente fijo con el CUIT de la empresa, y nombre y DNI en la factura desde $10.000.000. A ARCA se informa sin identificar: rechaza el CUIT del emisor como receptor. Cuál usa cada sucursal: D22 |
| D19 | 2 | ¿Cómo se guardan los impuestos del comprobante? | El IVA en los renglones y los tributos por jurisdicción en `DocumentoTributo`. Ver [Impuestos del comprobante](#impuestos-del-comprobante) | 2026-12-31: se aceptó la sugerencia. Sin tabla de IVA por alícuota en ventas, y con los tributos compartidos con compras |
| D20 | 2 | ¿La empresa es agente de percepción? ¿De qué impuestos y en qué provincias? | Preguntarlo al contador. Si no lo es, las tablas quedan preparadas y no se calcula nada | 2026-12-31: por ahora no se calcula ninguna percepción. Las tablas y la consulta quedan listas |
| D21 | 2 | ¿Cuándo se completan las categorías de IVA de ARCA (paso 3b)? | Antes del paso 4: todavía no hay facturas reales, y la categoría no se puede congelar hacia atrás | 2026-12-31: se aceptó la sugerencia |
| D22 | 2 | ¿El consumidor final es uno por sucursal o compartido? | Que cada sucursal diga cuál usa: sirve para los dos casos sin una opción de configuración. NetSuite lo resuelve igual (cliente por defecto en cada sucursal) | 2026-12-31: se aceptó la sugerencia. La marca `EsConsumidorFinal` se mantiene y el CUIT se repite solo entre los marcados |
| D23 | 2 | En una venta financiada, ¿dónde va el interés? | En su propio renglón, marcado con `TipoRenglon`. Depende de cómo se paga y no del artículo: dentro del artículo habría que prorratearlo y las ventas por artículo quedarían infladas | 2027-01-01: se aceptó la sugerencia |
| D24 | 2 | ¿Una venta a cuenta corriente admite anticipo? | Sí: el anticipo con cualquier medio de pago y el resto en cuotas | 2027-01-01: sí, opcional |
| D25 | 2 | ¿Qué habilita un código del gerente y a qué queda atado? | Solo decisiones comerciales. Al generarlo, a cliente, cuenta, motivo y tope; al usarlo, a la factura | 2027-01-01: se empieza con el límite y el descuento. A futuro, cada uno en su etapa: nota de crédito sin permiso, venta con cuotas vencidas y perdonar mora. Nunca: vender sin stock, tocar fecha o número, saltear datos de ARCA |
| D26 | 2 | ¿Se guarda la historia del límite de crédito? | Sí, en una tabla de solo inserción | 2027-01-01: se aceptó la sugerencia |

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
| Excepciones del gerente | Con un código de un solo uso, no con una aprobación directa. La observación es opcional |
| Tipos fijos de un renglón | Una letra con `CHECK`, sin tabla: ver el criterio en `AGENTS.md` §8 |
| Devolución parcial de mercadería | Dos notas de crédito: una que devuelve stock y otra por importe |

---

## Deuda conocida

| Deuda | Dónde | Cuándo resolverla |
|---|---|---|
| La baja controla que no haya stock o clientes asociados antes de escribir, sin bloqueo: si justo entre medio se asocia uno, la baja pasa igual | Baja de sucursal, punto de venta, artículo, envase y lista de precios | Si se ve en el uso: es una ventana de milisegundos |
| Dos altas en el mismo instante, una de consumidor final y otra de un cliente común, pueden quedar con el mismo CUIT. Y una sucursal puede quedar con un consumidor final que justo se desactivó: ahí la venta sin cliente se rechaza | `AddClienteUseCase`, `UpdateClienteUseCase`, `ValidadorSucursal` | Si se ve en el uso: es una ventana de milisegundos |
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

## Datos a cargar antes de vender

Los carga el usuario, más adelante (decidido el 2026-12-31). Hasta entonces la base de desarrollo no tiene sucursales ni clientes
consumidor final. El orden importa: la sucursal apunta a los dos primeros, que tienen que existir y estar activos.

- [ ] 1. **Punto de venta.** Uno de ejemplo para probar; el real, cuando lo dé ARCA. Sin él, la sucursal no emite facturas.
- [ ] 2. **Cliente Consumidor Final**: categoría `CF`, el CUIT de la empresa y `esConsumidorFinal: true`. Uno solo para compartir, o uno
  por sucursal con distinto código y el mismo CUIT.
- [ ] 3. **Sucursales**, cada una con su `puntoVentaId` y su `clienteConsumidorFinalId`. Sin este último, toda venta tiene que llevar un cliente.

El descuento de contado y los planes con interés están en el paso 2 de la [Etapa 2](#pasos-de-la-etapa-2).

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
| 2027-01-01 | **Etapa 2, parte 4a**: dos revisiones independientes. Corregidos: un límite de crédito con más de 2 decimales respondía 500, y dos bajas de clientes a la vez se trababan entre sí. Sumado un test con 600 ventas al azar que comprueba que los importes cierran al centavo | Sin commitear |
| 2027-01-01 | **Etapa 2, parte 4a**: venta a cuenta corriente con anticipo y cuotas, límite de crédito con su historial, deuda y disponible en las cuentas, y bajas que esperan a la venta en curso (cambia el contrato). Regla: la resiliencia va siempre con Polly | Sin commitear |
| 2027-01-01 | **Etapa 2, paso 4**: diseño de la venta a cuenta corriente y de los códigos del gerente (D23 a D26); script de esquema con sus tests, ensayado y aplicado en desarrollo, y scaffold corrido | Sin commitear |
| 2026-12-31 | **Etapa 2, paso 3b**: las 11 categorías de IVA de ARCA con su código y su letra; categoría congelada en la factura; consumidor final por sucursal, propio o compartido, y venta sin cliente (D21 y D22; cambia el contrato). Revisión independiente: corregido el script, que asignaba un consumidor final inactivo. Script aplicado y scaffold corrido | `4ce4f94` |
| 2026-12-31 | **Etapa 2, paso 3**: revisión independiente, sin bloqueantes. Corregidos: la clave repetida con otros datos, los formatos que aceptaban un salto de línea final y tests de catálogos inactivos. Plan de las categorías de IVA de ARCA (paso 3b) | `9e11aa6` |
| 2026-12-31 | **Etapa 2, paso 3**: script aplicado y scaffold corrido; factura de contado y con tarjeta, consulta y búsqueda de comprobantes (3 endpoints nuevos); `TratamientoIVA` en artículos y cliente consumidor final | `9e11aa6` |
| 2026-12-31 | **Etapa 2, paso 3**: diseño de la factura de contado, impuestos y consumidor final (D18 a D20); script de esquema con sus tests | `9e11aa6` |
| 2026-12-31 | **Etapa 2, paso 2**: script aplicado y scaffold corrido; proyecto `DCFacturacion`; endpoints de condiciones de venta, medios de pago, marcas de tarjeta y planes de financiación (14 nuevos); códigos `FAC_*` | `1819df0` |
| 2026-12-30 | **Etapa 2, paso 2**: diseño de los catálogos de venta (D17) y script de esquema con sus tests | `1819df0` |
| 2026-12-30 | **Etapa 2, paso 1**: ABM de puntos de venta y asignación a sucursales; numeración fiscal; `rowVersion` en sucursales y localidades (cambia el contrato); entidades de Facturación al día. Decisiones D7 y D16: una factura se anula siempre con nota de crédito | `1819df0` |
| 2026-12-30 | **Etapa 2, paso 0**: decisiones D5 a D9, D14 y D15; tablas `PuntoVenta` y `AutorizacionVenta`; cambios en `Comprobante`, `ComprobanteDetalle`, `Sucursal` y `Localidad`; tipos de comprobante A, B y C; 19 tests del esquema. Script aplicado en desarrollo y scaffold corrido. Revisión de `AGENTS.md` | `1819df0` |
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
