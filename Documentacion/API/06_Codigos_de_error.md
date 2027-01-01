# 6. Códigos de error

Todo error que devuelve la API sale de **un único catálogo**:
`Source/Business/BizCore/BizCore/Results/Errors.cs`. Esta tabla lo resume para quien consume la API.

## Cómo leer un error

- **`code`** es estable: la UI decide por él. Nunca se renombra.
- **`type`** define el status HTTP (ver [Convenciones](03_Convenciones.md#status-http)).
- **`message`** está en español para mostrar al usuario. Puede cambiar sin aviso, y algunos llevan datos (un id, un
  código de artículo, los minutos de bloqueo).

| Prefijo | Área |
|---|---|
| `GEN_` | Generales: validación, concurrencia, límites |
| `SEG_` | Seguridad |
| `CLI_` | Clientes |
| `CCT_` | Cuentas corrientes |
| `ART_` | Artículos y stock |
| `CAT_` | Catálogos: sucursales, puntos de venta y localidades |
| `LPR_` | Listas de precio |
| `DOC_` | Documentos y numeración |
| `FAC_` | Facturación |
| `ENV_` | Envases |

## Generales (`GEN_`)

| Código | Status | Significa |
|---|---|---|
| `GEN_SOLICITUD_INVALIDA` | 400 | Un campo del body no pasa la validación. Uno por campo, con `field` |
| `GEN_PARAMETROS_INVALIDOS` | 400 | Parámetros de query fuera de rango (búsqueda, paginación, fechas) |
| `GEN_ARGUMENTO_INVALIDO` | 400 | Un argumento inválido; el mensaje dice cuál |
| `GEN_USUARIO_REQUERIDO` | 400 | Falta el usuario que opera |
| `GEN_VERSION_REQUERIDA` | 400 | Falta la `rowVersion` en un PUT o DELETE |
| `GEN_NO_ENCONTRADO` | 404 | No existe la entidad pedida por id |
| `GEN_REGISTRO_MODIFICADO` | 409 | Otro usuario modificó el registro: recargar y reintentar |
| `GEN_SOLICITUD_DEMASIADO_GRANDE` | 413 | El body supera 1 MB |
| `GEN_INESPERADO` | 500 | Error no manejado (también si la base no responde al validar el token) |
| `GEN_TIEMPO_AGOTADO` | 504 | El request superó 30 segundos y se canceló |

## Seguridad (`SEG_`)

| Código | Status | Significa |
|---|---|---|
| `SEG_CLAVE_LONGITUD` | 400 | La clave no tiene entre 10 y 128 caracteres |
| `SEG_CLAVE_CONTIENE_USUARIO` | 400 | La clave contiene el nombre de usuario |
| `SEG_CLAVE_IGUAL_ACTUAL` | 400 | La clave nueva es igual a la actual |
| `SEG_REFERENCIA_INEXISTENTE` | 400 | Un grupo o permiso indicado no existe o no está vigente |
| `SEG_GRUPO_REPETIDO` | 400 | El mismo grupo cargado dos veces |
| `SEG_PERMISO_REPETIDO` | 400 | El mismo permiso cargado dos veces |
| `SEG_CREDENCIALES_INVALIDAS` | 401 | Usuario inexistente, clave incorrecta, sin clave o inactivo (no se distingue a propósito) |
| `SEG_USUARIO_BLOQUEADO` | 401 | Bloqueado por intentos fallidos; el mensaje dice cuántos minutos faltan |
| `SEG_SESION_INVALIDA` | 401 | Token vencido o sesión cerrada/revocada: renovar o volver a iniciar sesión |
| `SEG_SIN_PERMISO` | 403 | Falta el permiso de la acción |
| `SEG_DEBE_CAMBIAR_CLAVE` | 403 | Clave temporal: cambiarla antes de seguir |
| `SEG_USUARIO_NO_ENCONTRADO` | 404 | Usuario inexistente |
| `SEG_GRUPO_NO_ENCONTRADO` | 404 | Grupo inexistente |
| `SEG_NOMBRE_USUARIO_EN_USO` | 409 | El nombre de usuario existe o lo tuvo un usuario dado de baja (nunca se reutiliza) |
| `SEG_EMAIL_EN_USO` | 409 | El email lo tiene otro usuario |
| `SEG_GRUPO_CODIGO_EN_USO` | 409 | Ya existe un grupo con ese código |
| `SEG_GRUPO_NOMBRE_EN_USO` | 409 | Ya existe un grupo con ese nombre |
| `SEG_ADMINISTRADOR_EXISTENTE` | 409 | `crear-admin` con un administrador activo: usá `resetear-clave` |
| `SEG_USUARIO_SISTEMA` | 422 | El usuario `SISTEMA` no se modifica ni se da de baja |
| `SEG_AUTOBAJA` | 422 | Nadie se desactiva ni se da de baja a sí mismo |
| `SEG_CLAVE_ACTUAL_INCORRECTA` | 422 | La clave actual no coincide (cuenta como intento fallido) |
| `SEG_ULTIMO_ADMINISTRADOR` | 422 | El cambio dejaría al sistema sin administradores activos |
| `SEG_GRUPO_CON_USUARIOS` | 422 | El grupo tiene usuarios: sacalos antes de darlo de baja |
| `SEG_GRUPO_ADMINISTRADORES_NO_DISPONIBLE` | 422 | El grupo `ADMINISTRADORES` no existe, está inactivo o no tiene `USUARIOS_ADMINISTRAR` |
| `SEG_DEMASIADOS_INTENTOS` | 429 | Más ingresos por minuto que los permitidos desde esa IP |

## Clientes (`CLI_`)

| Código | Status | Significa |
|---|---|---|
| `CLI_DIRECCION_REQUERIDA` | 400 | El cliente tiene que tener al menos una dirección |
| `CLI_DIRECCION_PRINCIPAL_DUPLICADA` | 400 | Más de una dirección principal |
| `CLI_CONTACTO_PRINCIPAL_DUPLICADO` | 400 | Más de un contacto principal del mismo tipo |
| `CLI_CONTACTO_INVALIDO` | 400 | El valor no cumple el formato del tipo de contacto (email, teléfono…) |
| `CLI_REFERENCIA_INEXISTENTE` | 400 | Un id referenciado (categoría IVA, localidad, tipo…) no existe |
| `CLI_FILA_INVALIDA` | 400 | En el PUT, una dirección o contacto con id que no es del cliente, o repetido |
| `CLI_USUARIO_REQUERIDO` | 400 | Falta el usuario que opera |
| `CLI_NO_CREADO` / `CLI_NO_ACTUALIZADO` | 400 | No se pudo grabar el cliente |
| `CLI_NO_ENCONTRADO` | 404 | Cliente inexistente |
| `CLI_CUIT_DUPLICADO` | 409 | Ya existe un cliente con ese CUIT |
| `CLI_CODIGO_DUPLICADO` | 409 | Ya existe un cliente con ese código |
| `CLI_ADEUDA_ENVASES` | 422 | No se da de baja: adeuda envases |
| `CLI_DEUDA_CUENTA_CORRIENTE` | 422 | No se da de baja: tiene deuda propia o de sus autorizados |
| `CLI_CONSUMIDOR_FINAL_CATEGORIA` | 422 | El consumidor final tiene que ser de categoría `CF` |
| `CLI_CONSUMIDOR_FINAL_CON_CUENTA` | 422 | El consumidor final no puede tener cuenta corriente ni ser autorizado |
| `CLI_CONSUMIDOR_FINAL_DE_SUCURSAL` | 422 | Es el consumidor final de una sucursal: no se da de baja, desactiva ni desmarca |

## Cuentas corrientes (`CCT_`)

| Código | Status | Significa |
|---|---|---|
| `CCT_REFERENCIA_INEXISTENTE` | 400 | Un id referenciado (cliente, moneda o, al facturar, la cuenta) no existe |
| `CCT_NO_ENCONTRADA` | 404 | Cuenta corriente inexistente |
| `CCT_AUTORIZADO_NO_ENCONTRADO` | 404 | El autorizado no es de esa cuenta |
| `CCT_CUENTA_DUPLICADA` | 409 | El cliente ya tiene una cuenta en esa moneda |
| `CCT_AUTORIZADO_DUPLICADO` | 409 | El cliente ya está autorizado en la cuenta |
| `CCT_TIENE_DEUDA` | 422 | No se da de baja: la cuenta tiene deuda pendiente |
| `CCT_AUTORIZADO_ES_TITULAR` | 422 | El titular no puede ser autorizado de su propia cuenta |
| `CCT_AUTORIZADO_CON_DEUDA` | 422 | No se desvincula: el autorizado tiene deuda propia (sí se lo puede suspender) |
| `CCT_CONSUMIDOR_FINAL` | 422 | Al cliente consumidor final no se le abre una cuenta, ni se lo autoriza, ni se le vende a cuenta corriente |
| `CCT_CUENTA_INACTIVA` | 422 | No se compra con una cuenta inactiva |
| `CCT_CUENTA_DE_OTRA_MONEDA` | 422 | La cuenta y la venta son de distinta moneda |
| `CCT_COMPRADOR_NO_AUTORIZADO` | 422 | Quien compra no es el titular ni un autorizado vigente y sin suspender |
| `CCT_LIMITE_SUPERADO` | 422 | La compra, con su interés, pasa el límite de crédito. El mensaje dice por cuánto y cuánto queda disponible |
| `CCT_CUOTAS_EXCESIVAS` | 422 | El importe no alcanza para tantas cuotas de al menos un centavo |

## Artículos y stock (`ART_`)

| Código | Status | Significa |
|---|---|---|
| `ART_REFERENCIA_INEXISTENTE` | 400 | Un id referenciado (tipo, unidad, alícuota, sucursal, artículo) no existe o está dado de baja |
| `ART_FILA_INVALIDA` | 400 | En el PUT, un código con id que no es del artículo, o repetido |
| `ART_CODIGO_BARRAS_REPETIDO` | 400 | El mismo código de barras cargado dos veces en el request |
| `ART_MOVIMIENTO_SIN_LINEAS` | 400 | Un ajuste o transferencia sin artículos |
| `ART_ARTICULO_REPETIDO` | 400 | El mismo artículo en dos líneas |
| `ART_TIPO_AJUSTE_INVALIDO` | 400 | El tipo de comprobante no es un ajuste de stock vigente |
| `ART_TRANSFERENCIA_MISMA_SUCURSAL` | 400 | Origen y destino son la misma sucursal |
| `ART_NO_ENCONTRADO` | 404 | Artículo inexistente |
| `ART_MOVIMIENTO_NO_ENCONTRADO` | 404 | Movimiento de stock inexistente |
| `ART_CODIGO_DUPLICADO` | 409 | Ya existe un artículo con ese código |
| `ART_CODIGO_BARRAS_DUPLICADO` | 409 | El código de barras lo usa otro artículo |
| `ART_SERVICIO_CONTROLA_STOCK` | 422 | Un servicio no puede controlar stock |
| `ART_SIN_IVA_CON_ALICUOTA` | 422 | Exento o no gravado con una alícuota distinta de 0 % |
| `ART_UNIDAD_CON_MOVIMIENTOS` | 422 | No se cambia la unidad de un artículo con movimientos |
| `ART_CONTROL_STOCK_CON_STOCK` | 422 | No deja de controlar stock mientras tenga stock |
| `ART_CON_STOCK` | 422 | No se da de baja: tiene stock en alguna sucursal |
| `ART_STOCK_INSUFICIENTE` | 422 | No alcanza el stock; el mensaje dice qué artículo |
| `ART_ARTICULO_INACTIVO` | 422 | No se vende ni se mueve stock de un artículo inactivo |
| `ART_NO_CONTROLA_STOCK` | 422 | El artículo no controla stock |

## Catálogos (`CAT_`)

| Código | Status | Significa |
|---|---|---|
| `CAT_REFERENCIA_INEXISTENTE` | 400 | La provincia o el punto de venta indicado no existe, está inactivo o dado de baja |
| `CAT_SUCURSAL_NO_ENCONTRADA` | 404 | Sucursal inexistente o dada de baja |
| `CAT_PUNTO_VENTA_NO_ENCONTRADO` | 404 | Punto de venta inexistente o dado de baja |
| `CAT_LOCALIDAD_NO_ENCONTRADA` | 404 | Localidad inexistente o dada de baja |
| `CAT_SUCURSAL_CODIGO_EN_USO` | 409 | Ya existe una sucursal con ese código |
| `CAT_SUCURSAL_DESCRIPCION_EN_USO` | 409 | Ya existe una sucursal con esa descripción |
| `CAT_SUCURSAL_PREFIJO_EN_USO` | 409 | El prefijo lo usa o lo usó otra sucursal, aunque esté dada de baja (nunca se reutiliza) |
| `CAT_PUNTO_VENTA_NUMERO_EN_USO` | 409 | El número lo tiene o lo tuvo otro punto de venta, aunque esté dado de baja (nunca se reutiliza) |
| `CAT_LOCALIDAD_DUPLICADA` | 409 | Ya existe esa localidad en la provincia |
| `CAT_SUCURSAL_PREFIJO_USADO` | 422 | La sucursal ya numeró documentos: su prefijo no cambia más |
| `CAT_SUCURSAL_CON_STOCK` | 422 | Tiene stock de artículos o de envases: movelo antes de darla de baja |
| `CAT_PUNTO_VENTA_NUMERO_USADO` | 422 | El punto de venta ya numeró comprobantes: su número no cambia más |
| `CAT_PUNTO_VENTA_EN_USO` | 422 | Lo usa una sucursal vigente: asignale otro antes de darlo de baja |
| `CAT_LOCALIDAD_EN_USO` | 422 | La usa un cliente vigente: desactivala en lugar de darla de baja |

## Listas de precio (`LPR_`)

| Código | Status | Significa |
|---|---|---|
| `LPR_REFERENCIA_INEXISTENTE` | 400 | La moneda, el artículo o la lista indicada no existe, está dada de baja o inactiva |
| `LPR_LISTA_NO_ENCONTRADA` | 404 | Lista inexistente o dada de baja |
| `LPR_PRECIO_NO_ENCONTRADO` | 404 | Ese precio no está en la lista |
| `LPR_LISTA_NO_ASIGNADA` | 404 | El cliente no tiene esa lista |
| `LPR_LISTA_CODIGO_EN_USO` | 409 | Ya existe una lista con ese código |
| `LPR_PREDETERMINADA_EN_USO` | 409 | Otro usuario marcó otra lista como predeterminada en el mismo momento. Recargar y reintentar |
| `LPR_PRECIO_DUPLICADO` | 409 | El artículo ya tiene precio en la lista |
| `LPR_PRECIO_MODIFICADO` | 409 | Otro usuario cambió ese precio. Viene uno por artículo y no se guardó ninguno |
| `LPR_LISTA_YA_ASIGNADA` | 409 | El cliente ya tiene esa lista |
| `LPR_PREDETERMINADA_INACTIVA` | 422 | La predeterminada no puede quedar inactiva |
| `LPR_PREDETERMINADA_CON_BAJA` | 422 | La predeterminada no se da de baja |
| `LPR_LISTA_CON_CLIENTES` | 422 | La tiene algún cliente vigente: quitársela o desactivar la lista |
| `LPR_LISTA_REQUERIDA` | 422 | El cliente tiene varias listas en esa moneda y no se eligió ninguna |
| `LPR_LISTA_NO_DISPONIBLE` | 422 | La lista elegida no es del cliente, está inactiva o es de otra moneda |
| `LPR_ARTICULO_SIN_PRECIO` | 422 | El artículo no está en la lista del cliente ni en la predeterminada: no se vende |

## Documentos (`DOC_`)

| Código | Status | Significa |
|---|---|---|
| `DOC_NUMERO_EN_USO` | 409 | El número tomado ya existe: la numeración está desincronizada. No se reintenta solo; avisar al administrador |
| `DOC_NUMERACION_DESINCRONIZADA` | 409 | El próximo número fiscal no es el siguiente al último emitido (contador atrasado o adelantado). Avisar al administrador |
| `DOC_FECHA_ANTERIOR` | 422 | La fecha es anterior a la del último comprobante de ese tipo y punto de venta |
| `DOC_FECHA_FUTURA` | 422 | La fecha de un comprobante fiscal es posterior a la de hoy |
| `DOC_SUCURSAL_SIN_PUNTO_VENTA` | 422 | La sucursal no tiene un punto de venta asignado |
| `DOC_PUNTO_VENTA_INACTIVO` | 422 | El punto de venta de la sucursal está inactivo |

Los cinco últimos los devuelve la emisión de facturas (`POST MIGASOFT/facturas`).

## Facturación (`FAC_`)

| Código | Status | Significa |
|---|---|---|
| `FAC_REFERENCIA_INEXISTENTE` | 400 | La referencia indicada (sucursal, cliente, artículo, condición, medio, marca o plan) no existe, está dada de baja o inactiva |
| `FAC_PAGO_SIN_REFERENCIA` | 400 | Ese medio de pago lleva número de cupón o de transferencia |
| `FAC_PAGO_SIN_MARCA` | 400 | El pago con tarjeta lleva la marca |
| `FAC_PAGO_NO_ES_TARJETA` | 400 | Se mandó marca o plan en un medio que no es tarjeta |
| `FAC_CAMBIO_PRECIO_SIN_PERMISO` | 403 | Cambiar el precio o dar un descuento pide `COMPROBANTES_CAMBIAR_PRECIO` |
| `FAC_COMPROBANTE_NO_ENCONTRADO` | 404 | Comprobante inexistente, o el documento no es de un cliente |
| `FAC_CLAVE_EMISION_EN_USO` | 409 | Esa clave ya se usó en otra venta: generar una nueva |
| `FAC_CLIENTE_INACTIVO` | 422 | No se le vende a un cliente inactivo |
| `FAC_PAGOS_NO_COINCIDEN` | 422 | Los pagos, más lo financiado en cuenta corriente, no suman el total. El mensaje dice los dos importes: puede haber cambiado un precio |
| `FAC_IMPORTE_EXCESIVO` | 422 | El importe supera el tope: suele ser un error de tipeo |
| `FAC_CONTADO_FINANCIADO` | 422 | Contado no admite cuotas ni interés |
| `FAC_TARJETA_SIN_PLAN` | 422 | La condición Tarjeta lleva un pago con tarjeta de crédito y plan |
| `FAC_DEBITO_CON_PLAN` | 422 | El débito es en un pago |
| `FAC_PLAN_DE_OTRA_MARCA` | 422 | El plan no es de la tarjeta indicada |
| `FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL` | 422 | Venta sin cliente en una sucursal que no tiene consumidor final asignado |
| `FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE` | 422 | Ese consumidor final no es el asignado a la sucursal |
| `FAC_RECEPTOR_REQUERIDO` | 422 | Consumidor final desde $10.000.000: faltan nombre y DNI |
| `FAC_RECEPTOR_NO_CORRESPONDE` | 422 | Se mandó `receptor` en una venta a un cliente con CUIT |
| `FAC_CHEQUE_NO_DISPONIBLE` | 422 | Todavía no se cobra con cheque |
| `FAC_CUENTA_CORRIENTE_REQUERIDA` | 422 | La condición Cuenta Corriente lleva la cuenta, el importe y las cuotas |
| `FAC_CUENTA_CORRIENTE_NO_CORRESPONDE` | 422 | Se mandó `cuentaCorriente` con otra condición de venta |
| `FAC_PLAN_PROPIO_INEXISTENTE` | 422 | No hay un plan propio activo con esa cantidad de cuotas |
| `FAC_CONDICION_VENTA_NO_ENCONTRADA` | 404 | Condición de venta inexistente |
| `FAC_MARCA_TARJETA_NO_ENCONTRADA` | 404 | Marca inexistente o dada de baja |
| `FAC_PLAN_NO_ENCONTRADO` | 404 | Plan inexistente o dado de baja |
| `FAC_MARCA_TARJETA_EN_USO` | 409 | Ya existe una marca con esa descripción |
| `FAC_PLAN_DESCRIPCION_EN_USO` | 409 | Ya existe un plan con esa descripción |
| `FAC_PLAN_CUOTAS_EN_USO` | 409 | Ya hay un plan propio, activo o no, con esa cantidad de cuotas |
| `FAC_MARCA_TARJETA_CON_PLANES` | 422 | La marca tiene planes vigentes: darlos de baja primero o desactivar la marca |

## Envases (`ENV_`)

| Código | Status | Significa |
|---|---|---|
| `ENV_REFERENCIA_INEXISTENTE` | 400 | Un id referenciado (envase, sucursal, cliente) no existe o está dado de baja |
| `ENV_NO_ENCONTRADO` | 404 | Envase inexistente |
| `ENV_MOVIMIENTO_NO_ENCONTRADO` | 404 | Movimiento de kardex inexistente |
| `ENV_TIPO_MOV_NO_ENCONTRADO` | 404 | Tipo de movimiento inexistente |
| `ENV_CODIGO_DUPLICADO` | 409 | Ya existe un envase vigente con ese código |
| `ENV_STOCK_NEGATIVO` | 422 | El movimiento dejaría stock negativo |
| `ENV_STOCK_INSUFICIENTE` | 422 | No alcanza el stock de la sucursal |
| `ENV_SALDO_A_FAVOR` | 422 | El cliente quedaría con envases a favor |
| `ENV_CLIENTE_NO_ADEUDA` | 422 | Devolución de un cliente que no adeuda ese envase |
| `ENV_TIPO_MOV_IMPACTO_INVALIDO` | 422 | El tipo de movimiento tiene un impacto que no es `S` ni `R` |
| `ENV_CON_STOCK` | 422 | No se da de baja: tiene stock en alguna sucursal |
| `ENV_ADEUDADO_POR_CLIENTES` | 422 | No se da de baja: algún cliente lo adeuda |

Definidos y sin uso (reservados): `ENV_ENVASES_NO_ENCONTRADOS`, `ENV_TIPOS_MOV_NO_ENCONTRADOS`,
`ENV_CLIENTE_SIN_MOVIMIENTOS`. Una búsqueda vacía nunca los devuelve: devuelve una lista vacía.

## Agregar un código

1. Agregalo en la clase de su área en `Errors.cs` (`static readonly` si el mensaje es fijo; método si lleva datos).
2. Elegí el `ErrorType` con la tabla de status.
3. Sumalo a esta tabla y al [Changelog](07_Changelog.md).
