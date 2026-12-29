# Hoja de ruta — MIGASOFT

Qué está hecho, qué falta, en qué orden conviene seguir y qué hay que decidir antes de cada etapa. Es el punto de
partida para retomar el desarrollo: las reglas de código están en [AGENTS.md](AGENTS.md) y cómo funciona lo que ya
existe, en [Documentacion/API](Documentacion/API/README.md).

> **Verificado contra el código el 2026-12-28** (commit `349a72c` más los cambios de las Etapas 0 y 1, todavía sin
> commit): compila con 0 errores, 805 tests en verde (322 de unidad, 443 de integración y 40 de arquitectura) y 92
> endpoints.
> Sin paquetes vulnerables conocidos. Este documento cubre solo la API.

## Resumen

- **La base está terminada**: seguridad, clientes, cuentas corrientes, artículos, stock, envases, numeración y
  listas de precio.
- **Falta vender y cobrar**: facturación, recibos y tesorería tienen tablas y entidades, sin lógica.
- **Próximo paso**: la [Etapa 2](#etapa-2--facturación-sin-arca), que necesita cerrar antes [D5 a D9](#decisiones-pendientes).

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
| Documentos | 🟡 Parcial | Numeración interna con prefijo de sucursal | Numeración fiscal con punto de venta (Etapa 2) |
| Envases | ✅ Completo | ABM, stock, movimientos y deuda de envases | Paginar dos consultas |
| Impuestos | ✅ Completo | Lectura de alícuotas y categorías de IVA, con datos iniciales | Códigos de ARCA (Etapa 4) |
| Catálogos | ✅ Completo | Lectura de monedas y provincias; ABM de sucursales y localidades | `RowVersion` (ver [Deuda](#deuda-conocida)) |
| Listas de precio | ✅ Completo | ABM, precios por lote, listas de cada cliente y qué precio paga | Opción de menú (con su pantalla) |
| Facturación | 🔴 Solo esquema | 8 tablas y sus entidades | Todo (Etapas 2 y 4) |
| Tesorería | 🔴 Solo esquema | 4 tablas y sus entidades | Todo (Etapa 5) |
| Caja, Compras, Reportes, Contabilidad | ⚪ No existen | — | Ver [Módulos nuevos](#módulos-nuevos) |

### Piezas listas para reutilizar

No reimplementarlas: son las que garantizan numeración, stock y atomicidad.

| Pieza | Qué resuelve | Límite actual |
|---|---|---|
| `EmisorDocumentos` (`BizDocumentos`) | Toma el número y guarda el `Documento` | Solo numeración interna: lanza una excepción si el objeto exige punto de venta |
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

**Cambios de esquema necesarios** (los scripts de hoy no alcanzan)

| Tabla | Problema | Cambio |
|---|---|---|
| `ComprobanteDetalle` | Congela descripción y alícuota, pero no la unidad | Agregar el símbolo de la unidad |
| `Comprobante` | `CondicionVentaId` es `NOT NULL` y un recibo no tiene condición de venta | Permitir `NULL` (lo usa la Etapa 3) |
| `TipoComprobante`, `SecuenciaObjeto` | Las semillas de facturas y de la serie `COMPROBANTE` están comentadas | Activarlas con guarda por `Codigo`, como pide el comentario del script |
| `PlanFinanciacion` | La semilla del plan base está comentada | Activarla o definir que sin plan se usa `CondicionVenta.DiasVencimiento` |
| Punto de venta | No existe el maestro: no hay qué asigne un punto de venta a una sucursal | Tabla nueva ([D5](#decisiones-pendientes)) |

**Qué hace la emisión, en orden**

1. Validar todo **antes** de abrir la transacción: cliente, precios (`ResolvedorPrecios`), artículos activos, condición de venta, cuenta y autorizado.
2. Calcular importes en `Domain`, como funciones puras.
3. Emitir el `Documento` y guardar `Comprobante`, su detalle y los medios de pago.
4. Mover stock con `RegistradorStock`: solo líneas con `Articulo.ControlaStock` y si `Comprobante.AfectaStock`.
5. Si va a cuenta corriente, generar las cuotas en `ComprobanteVencimiento`.

**Reglas que no se pueden olvidar**

- Un comprobante a cuenta corriente solo se emite si su `ClienteId` es el titular o un autorizado **vigente y activo**
  de esa cuenta. Está documentada y ningún código la aplica todavía.
- `ClienteId` es quien compró; `ClienteCuentaCorrienteId`, la cuenta que responde.
- La moneda del comprobante tiene que ser la de la cuenta: nunca se suman monedas distintas.
- La lista de precios elegida tiene que ser una de las del cliente, activa: lo valida la API. Con varias listas y ninguna
  elegida, se rechaza; nunca se elige una en silencio.
- El límite de crédito se controla **bajo concurrencia**: dos ventas simultáneas no pueden superarlo juntas.
- Una nota de crédito apunta a su factura con `DocumentoOrigenId` y no puede devolver más de lo facturado.
- Un documento no se borra ni se edita: se anula, y su número queda consumido.
- Descripción, precio, alícuota, unidad y cotización se congelan al emitir.
- La suma de las cuotas tiene que dar el total exacto: definir en cuál va la diferencia de redondeo.

**Alcance**

- [ ] Numeración con punto de venta en `EmisorDocumentos` (con los mismos tests de concurrencia que la interna).
- [ ] Catálogos: condiciones de venta, medios de pago, marcas de tarjeta y planes de financiación.
- [ ] Emitir factura, nota de crédito y nota de débito.
- [ ] Consultar un comprobante y buscar paginado por fecha, cliente, tipo y número.
- [ ] Anulación ([D7](#decisiones-pendientes)).
- [ ] Estado de cuenta: saldo del titular y cuotas pendientes.
- [ ] Permisos `COMPROBANTES_VER`, `_EMITIR` y `_ANULAR`, más las opciones de menú.

**Decidir antes**: [D5 a D9](#decisiones-pendientes).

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
| D5 | 2 | ¿Cómo se asignan los puntos de venta? | Tabla `PuntoVenta` con su sucursal | |
| D6 | 2 | ¿Se puede cambiar el precio o dar un descuento al vender? | Sí, con un permiso propio | |
| D7 | 2 | ¿Cómo se anula una venta? | Con CAE, siempre por nota de crédito. Sin CAE, anulación que devuelve el stock | |
| D8 | 2 | ¿Una venta mueve envases? Hoy `Envase` y `Articulo` no están relacionados, y se separaron a propósito | Mantenerlos separados: la pantalla carga el movimiento de envases junto a la venta | |
| D9 | 2 | ¿Qué pasa al superar el límite de crédito? | Rechazar, con un permiso para autorizar la excepción | |
| D10 | 2 | ¿Hace falta vender sin comprobante fiscal, por ejemplo con remito? | Definirlo antes de la numeración: cambia qué series se usan | 2026-12-28: hay remitos, con numeración propia, pero respaldan la entrega: la venta siempre se factura. Ver [Etapa 2b](#etapa-2b--remitos) |
| D11 | 3 | ¿La mora se cobra con una nota de débito o solo se informa? | Nota de débito al cobrar | |
| D12 | 5 | Al rechazarse un cheque, ¿cómo vuelve la deuda? | Nota de débito al cliente; no se anula el recibo original | |
| D13 | — | ¿El stock negativo sigue prohibido? Se definió así "por ahora" | Mantenerlo | |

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

---

## Deuda conocida

| Deuda | Dónde | Cuándo resolverla |
|---|---|---|
| La baja controla que no haya stock o clientes asociados antes de escribir, sin bloqueo: si justo entre medio se asocia uno, la baja pasa igual | Baja de sucursal, artículo, envase y lista de precios | Si se ve en el uso: es una ventana de milisegundos |
| `Sucursal` y `Localidad` no tienen `RowVersion`: si dos usuarios editan la misma a la vez, queda el último cambio | `Sucursal.sql`, `Localidad.sql` | Cuando se vuelva a cambiar el esquema (Etapa 2). Agrega `rowVersion` al contrato |
| El prefijo de una sucursal puede cambiarse en el instante en que emite su primer documento. No repite números: ese prefijo ya no lo puede tomar otra | `UpdateSucursalUseCase` | Menor |
| Los movimientos de envases no tienen numeración de control: `EnvaseKardex` no apunta a un `Documento` | `EnvaseKardex.sql`, `AddMovimientoEnvaseKardexUseCase` | Con el próximo cambio de esquema (Etapa 2). Definir qué pasa con los movimientos ya cargados |
| Consultas sin tope | `EnvaseRepository.GetAllAsync`, `EnvaseKardexRepository.GetAllMovimientosKardexAsync` | Antes de producción |
| No hay cómo anular un ajuste ni una transferencia | `BizArticulos` | Decidido: documento inverso. Conviene junto con la anulación de ventas (Etapa 2) |
| Entidades mutables (`= null!`) | `Biz*/Entities` | Al escribir la lógica de cada módulo |
| Una IPv4 puede quedar en la bitácora como `::ffff:1.2.3.4` | `UsuarioEventoSeguridad` | Menor |
| No hay integración continua | El repo no tiene pipeline | Cuando haya un servidor o más de un desarrollador |

---

## Trampas al retomar

- **La base manda**: es DB-first, sin migraciones. Se edita el script, se aplica a la base, se corre el scaffold y se
  actualiza la entidad espejo (`AGENTS.md` §8). Un script cambiado no toca la base de desarrollo por sí solo.
- **Los tests simulan la deuda por SQL**: `PruebaIntegracion.AgregarDeudaAsync` crea un tipo `FCPRB` y una serie
  `COMPROBANTE` con prefijo interno. Al activar las semillas reales (que exigen punto de venta), revisar ese helper en el
  mismo cambio.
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

## Cómo mantener este documento

- Al terminar algo, marcar su casilla y actualizar [Estado actual](#estado-actual), en el mismo cambio que el código.
- Al tomar una decisión, completarla en la tabla. Si es una regla permanente, va también a `AGENTS.md`.
- Lo que ya funciona se explica en `Documentacion/API`: acá solo se enlaza.
- Actualizar la fecha y el commit del encabezado cuando se vuelva a verificar contra el código.
