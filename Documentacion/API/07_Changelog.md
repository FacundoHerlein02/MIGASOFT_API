# 7. Changelog

Cambios de la API que afectan a quien la consume: endpoints, contratos, códigos de error y comportamiento.
Lo más nuevo arriba. La API no tiene versiones numeradas todavía: cada entrada lleva la fecha.

## Cómo anotar un cambio

- Una línea por cambio, en la sección **Sin publicar**, en el mismo cambio que el código.
- Etiqueta al principio: **Agregado**, **Cambiado**, **Quitado**, **Corregido**, **Seguridad**.
- Marcá con ⚠️ todo lo que **rompe el contrato** (renombrar, quitar o cambiar el tipo de un campo, una ruta o un
  código): la UI se rompe en silencio.
- Al publicar, la sección **Sin publicar** pasa a llevar la fecha.

## Sin publicar

- **Agregado** Login, renovación y logout: `POST MIGASOFT/sesiones`, `POST MIGASOFT/sesiones/renovaciones`,
  `GET` y `DELETE MIGASOFT/sesiones/actual`. Token JWT de 15 minutos y refresh token con rotación estricta.
- **Agregado** Cambio de la propia clave (`PUT MIGASOFT/usuarios/actual/clave`), reseteo por un administrador
  (`POST MIGASOFT/usuarios/{id}/reseteos-clave`) y cierre de todas las sesiones de un usuario
  (`DELETE MIGASOFT/usuarios/{id}/sesiones`).
- **Agregado** Menú del usuario: `GET MIGASOFT/usuarios/actual/menu`.
- **Agregado** Comandos de consola `crear-admin` y `resetear-clave`.
- **Agregado** `GET /health` para el monitoreo.
- **Seguridad** ⚠️ Todo endpoint exige token, y la escritura un permiso. El usuario que opera sale del token:
  ningún request ni query lleva `userId`.
- **Seguridad** Límite de ingresos por minuto por IP (429 `SEG_DEMASIADOS_INTENTOS`), bloqueo por intentos fallidos
  (`SEG_USUARIO_BLOQUEADO`) y clave temporal (403 `SEG_DEBE_CAMBIAR_CLAVE`).
- **Seguridad** Encabezados de seguridad en toda respuesta y `X-Forwarded-For` solo desde proxies de confianza.
- **Agregado** Topes por request: 1 MB de body (413 `GEN_SOLICITUD_DEMASIADO_GRANDE`) y 30 segundos
  (504 `GEN_TIEMPO_AGOTADO`).
- **Agregado** Consulta de los catálogos que faltaban: `GET MIGASOFT/monedas`, `categorias-iva`, `provincias`,
  `provincias/{provinciaId}/localidades`, `tipos-direccion` y `tipos-contacto`.
- **Agregado** ABM de sucursales (`MIGASOFT/sucursales`), con los permisos `SUCURSALES_ALTA`, `SUCURSALES_MODIFICAR` y
  `SUCURSALES_BAJA`.
- **Agregado** ABM de localidades (`MIGASOFT/localidades`), con los permisos `CATALOGOS_*`.
- **Agregado** Códigos de error `CAT_*`.
- **Agregado** Listas de precio: ABM (`MIGASOFT/listas-precio`), precios por lote (`.../{listaPrecioId}/precios`), listas de
  cada cliente (`MIGASOFT/clientes/{clienteId}/listas-precio`) y qué precio paga (`MIGASOFT/clientes/{clienteId}/precios`).
  Permisos `LISTAS_PRECIO_*` y códigos de error `LPR_*`.
- **Corregido** Usuario, código de grupo, prefijo de sucursal, tratamiento de IVA y DNI ya no aceptan un salto de línea al final (400).
- **Corregido** Una fila `null` dentro de una lista del pedido (líneas de stock, códigos de artículo, direcciones, contactos,
  cuentas corrientes, movimientos de envases, excepciones de permisos, precios) respondía 500. Ahora responde 400
  `GEN_SOLICITUD_INVALIDA` y `field` dice cuál es (`Lineas[0]`).
- **Corregido** La documentación de la paginación nombraba `numeroPagina` y `tamanioPagina`: la respuesta trae `pagina` y
  `tamanio`.
- **Agregado** ABM de puntos de venta (`MIGASOFT/puntos-venta`), con los permisos `SUCURSALES_*`, y `puntoVentaId` en la
  sucursal: con cuál factura. Códigos de error `CAT_PUNTO_VENTA_*`.
- **Cambiado** ⚠️ Modificar o dar de baja una sucursal o una localidad exige `rowVersion` (en el body del `PUT` y en la query
  del `DELETE`). El GET ahora la devuelve. Si otro usuario la cambió antes: 409 `GEN_REGISTRO_MODIFICADO`.
- **Cambiado** ⚠️ El `PUT` de una sucursal lleva también `puntoVentaId`: si no viene, la sucursal se queda sin punto de venta.
- **Agregado** Numeración fiscal por punto de venta y tipo, para Facturación. Códigos de error
  `DOC_NUMERACION_DESINCRONIZADA`, `DOC_FECHA_ANTERIOR`, `DOC_FECHA_FUTURA`,
  `DOC_SUCURSAL_SIN_PUNTO_VENTA` y `DOC_PUNTO_VENTA_INACTIVO`.
- **Agregado** Catálogos de Facturación: consulta de condiciones de venta (`MIGASOFT/condiciones-venta`) y cambio de su
  descuento, consulta de medios de pago (`MIGASOFT/medios-pago`), y ABM de marcas de tarjeta (`MIGASOFT/marcas-tarjeta`) y de
  planes de financiación (`MIGASOFT/planes-financiacion`). Permisos `FINANCIACION_*` y códigos de error `FAC_*`.
- **Agregado** Facturas de contado y con tarjeta: `POST MIGASOFT/facturas`, y su consulta y búsqueda en
  `MIGASOFT/comprobantes`. Permisos `COMPROBANTES_*` y sus códigos de error `FAC_*`.
- **Agregado** `tratamientoIVA` en los artículos: gravado, exento o no gravado. Opcional al cargar; sin él no cambia nada. Código de
  error `ART_SIN_IVA_CON_ALICUOTA`.
- **Agregado** `esConsumidorFinal` en los clientes, para vender a quien no da sus datos. Opcional al cargar. Códigos de error
  `CLI_CONSUMIDOR_FINAL_*` y `CCT_CONSUMIDOR_FINAL`.
- **Agregado** Datos iniciales de monedas (ARS y USD) y de categorías de IVA (RI, MO, EX y CF).
- **Agregado** Las 11 categorías de IVA de ARCA, con `letraFactura` en `GET MIGASOFT/categorias-iva`. La factura guarda la que tenía el
  cliente al emitir: `receptor.categoriaIVA` en `GET MIGASOFT/comprobantes/{id}`.
- **Agregado** `clienteConsumidorFinalId` en la sucursal, propio o compartido. `clienteId` pasa a ser opcional en
  `POST MIGASOFT/facturas`: sin él, la venta va a ese cliente. Códigos de error `FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL`,
  `FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE` y `CLI_CONSUMIDOR_FINAL_DE_SUCURSAL`.
- **Cambiado** ⚠️ El `PUT` de una sucursal lleva también `clienteConsumidorFinalId`: si no viene, se queda sin consumidor final.
- **Cambiado** Puede haber varios clientes con `esConsumidorFinal`, con el mismo CUIT entre ellos.
- **Quitado** ⚠️ El código de error `CLI_CONSUMIDOR_FINAL_EN_USO`: ya no hay uno solo.
- **Agregado** Venta a cuenta corriente: `cuentaCorriente` en `POST MIGASOFT/facturas`, con anticipo opcional y cuotas propias.
  `GET MIGASOFT/comprobantes/{id}` suma `cuentaCorriente` (titular, plan y cuotas) y el `tipo` de cada renglón. Códigos de error
  `CCT_LIMITE_SUPERADO`, `CCT_COMPRADOR_NO_AUTORIZADO`, `CCT_CUENTA_INACTIVA`, `CCT_CUENTA_DE_OTRA_MONEDA`,
  `CCT_CUOTAS_EXCESIVAS`, `FAC_CUENTA_CORRIENTE_REQUERIDA`, `FAC_CUENTA_CORRIENTE_NO_CORRESPONDE` y `FAC_PLAN_PROPIO_INEXISTENTE`.
- **Agregado** `deuda` y `disponible` en las cuentas corrientes. Cada cambio del límite de crédito queda registrado.
- **Cambiado** El límite de crédito admite hasta 2 decimales (400 `GEN_SOLICITUD_INVALIDA`): antes se redondeaba sin avisar.
- **Quitado** ⚠️ El código de error `FAC_CUENTA_CORRIENTE_NO_DISPONIBLE`.
- **Corregido** La documentación de la numeración fiscal decía que ningún endpoint emite facturas.
- **Seguridad** `Microsoft.Bcl.Cryptography` pasa a la 10.0.16: la 10.0.2 tenía una denegación de servicio
  (GHSA-jhxf-6qff-p2jg). El servidor necesita el runtime .NET 10.0.16 o posterior.

## 2026-12-05 — Artículos, stock y usuarios

- **Agregado** ABM de artículos con códigos de barras (`MIGASOFT/articulos`).
- **Agregado** Stock por sucursal y kardex general, paginados (`GET MIGASOFT/articulos/stock`, `.../kardex`).
- **Agregado** Ajustes de stock (`MIGASOFT/movimientos-stock`) y transferencias entre sucursales
  (`POST MIGASOFT/transferencias-stock`), numerados con la serie de cada sucursal.
- **Agregado** Catálogos de tipos de artículo, unidades de medida y alícuotas de IVA (solo lectura).
- **Agregado** ABM de usuarios y grupos, y consulta de permisos (`MIGASOFT/usuarios`, `MIGASOFT/grupos`,
  `MIGASOFT/permisos`).

## 2026-11-30 — Cuentas corrientes y estándar REST

- **Agregado** ABM de cuentas corrientes y de sus autorizados (`MIGASOFT/cuentas-corrientes`).
- **Cambiado** ⚠️ Todas las rutas pasan al estándar REST: recursos en plural y `kebab-case`, sin verbos en la URL,
  alta con 201 + `Location`.
- **Agregado** Suite de tests de arquitectura, unidad e integración, con la foto del contrato.

## 2026-11-22 — Clientes

- **Agregado** `rowVersion` (concurrencia optimista) en el cliente: 409 `GEN_REGISTRO_MODIFICADO`.
- **Agregado** `GET MIGASOFT/clientes/{id}` con la ficha completa.
- **Agregado** Validación de contactos según el formato de su tipo (`CLI_CONTACTO_INVALIDO`).

## 2026-11-15 — Refactor y modelo de datos

- **Cambiado** Refactor de la API a Clean Architecture y tablas nuevas en la base.
- **Cambiado** `AppDbContext` y entidades regenerados (DB-first).

## 2026-10-31 — Import inicial

- Primer versionado del repositorio.
