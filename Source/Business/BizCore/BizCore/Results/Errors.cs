using System.Globalization;

namespace BizCore.Results;

public static class Errors
{
    public static class Generales
    {
        public static readonly AppError UsuarioRequerido =
            new(ErrorType.Validation, "GEN_USUARIO_REQUERIDO", "El usuario es obligatorio.");

        public static readonly AppError SolicitudInvalida =
            new(ErrorType.Validation, "GEN_SOLICITUD_INVALIDA", "La solicitud no es válida.");

        public static readonly AppError ParametrosInvalidos =
            new(ErrorType.Validation, "GEN_PARAMETROS_INVALIDOS", "Parámetros inválidos.");

        public static readonly AppError Inesperado =
            new(ErrorType.Unexpected, "GEN_INESPERADO", "Ocurrió un error inesperado.");

        // Concurrencia optimista: códigos genéricos para que la UI maneje igual cualquier entidad (recargar y reintentar).
        public static readonly AppError VersionRequerida =
            new(ErrorType.Validation, "GEN_VERSION_REQUERIDA", "Falta la versión del registro. Recargá los datos e intentá de nuevo.");

        public static readonly AppError RegistroModificado =
            new(ErrorType.Conflict, "GEN_REGISTRO_MODIFICADO", "Otro usuario modificó el registro. Recargá los datos e intentá de nuevo.");

        // Los dos los responde el pipeline (LimitesExtensions), antes de llegar a un controller.
        public static readonly AppError SolicitudDemasiadoGrande =
            new(ErrorType.PayloadTooLarge, "GEN_SOLICITUD_DEMASIADO_GRANDE", "La solicitud supera el tamaño permitido.");

        public static readonly AppError TiempoAgotado =
            new(ErrorType.Timeout, "GEN_TIEMPO_AGOTADO", "La operación tardó demasiado y se canceló. Intentá de nuevo.");

        public static AppError ArgumentoInvalido(string detalle) =>
            new(ErrorType.Validation, "GEN_ARGUMENTO_INVALIDO", detalle);

        public static AppError NoEncontrado(string entidad, string id) =>
            new(ErrorType.NotFound, "GEN_NO_ENCONTRADO", $"No se encontró {entidad} con id {id}.");
    }

    public static class Clientes
    {
        public static readonly AppError UsuarioRequerido =
            new(ErrorType.Validation, "CLI_USUARIO_REQUERIDO", "El UserId es obligatorio.");

        public static readonly AppError NoCreado =
            new(ErrorType.Validation, "CLI_NO_CREADO", "Error al crear el cliente.");

        public static readonly AppError NoActualizado =
            new(ErrorType.Validation, "CLI_NO_ACTUALIZADO", "Error al actualizar el cliente.");

        public static readonly AppError NoEncontrado =
            new(ErrorType.NotFound, "CLI_NO_ENCONTRADO", "Cliente no encontrado.");

        public static readonly AppError CuitDuplicado =
            new(ErrorType.Conflict, "CLI_CUIT_DUPLICADO", "Ya existe un cliente con ese CUIT.");

        public static readonly AppError CodigoDuplicado =
            new(ErrorType.Conflict, "CLI_CODIGO_DUPLICADO", "Ya existe un cliente con ese código.");

        public static readonly AppError DireccionRequerida =
            new(ErrorType.Validation, "CLI_DIRECCION_REQUERIDA", "El cliente debe tener al menos una dirección.");

        // Una sola principal por cliente (p. ej. la fiscal); el resto son secundarias (entregas, respaldo).
        public static readonly AppError DireccionPrincipalDuplicada =
            new(ErrorType.Validation, "CLI_DIRECCION_PRINCIPAL_DUPLICADA",
                "Solo puede haber una dirección principal. Las demás tienen que ser secundarias.");

        public static AppError ContactoPrincipalDuplicado(int tipoContactoId) =>
            new(ErrorType.Validation, "CLI_CONTACTO_PRINCIPAL_DUPLICADO",
                $"Hay más de un contacto principal para el tipo de contacto {tipoContactoId}.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "CLI_REFERENCIA_INEXISTENTE", $"No existe {campo} con id {id}.");

        public static AppError ContactoInvalido(string valor, string tipoContacto) =>
            new(ErrorType.Validation, "CLI_CONTACTO_INVALIDO", $"'{valor}' no es un valor válido para {tipoContacto}.");

        public static AppError FilaInvalida(string fila, int id) =>
            new(ErrorType.Validation, "CLI_FILA_INVALIDA", $"La {fila} con id {id} no pertenece al cliente o está repetida.");

        public static readonly AppError AdeudaEnvases =
            new(ErrorType.Business, "CLI_ADEUDA_ENVASES", "El cliente adeuda envases. No se puede dar de baja.");

        public static readonly AppError DeudaCuentaCorriente =
            new(ErrorType.Business, "CLI_DEUDA_CUENTA_CORRIENTE",
                "El cliente tiene deuda pendiente en cuenta corriente. No se puede dar de baja.");

        // Sin él, la sucursal no podría venderle a quien no da sus datos.
        public static readonly AppError ConsumidorFinalDeSucursal =
            new(ErrorType.Business, "CLI_CONSUMIDOR_FINAL_DE_SUCURSAL",
                "Es el consumidor final de una sucursal: no se puede dar de baja, desactivar ni desmarcar. Asignale otro a la sucursal antes.");

        public static readonly AppError ConsumidorFinalCategoria =
            new(ErrorType.Business, "CLI_CONSUMIDOR_FINAL_CATEGORIA",
                "El cliente consumidor final tiene que tener la categoría de IVA Consumidor Final.");

        // No se sabe quién compró: no hay a quién reclamarle la deuda.
        public static readonly AppError ConsumidorFinalConCuenta =
            new(ErrorType.Business, "CLI_CONSUMIDOR_FINAL_CON_CUENTA",
                "El cliente consumidor final no puede tener cuenta corriente ni estar autorizado en otra.");
    }

    public static class CuentasCorrientes
    {
        public static readonly AppError NoEncontrada =
            new(ErrorType.NotFound, "CCT_NO_ENCONTRADA", "Cuenta corriente no encontrada.");

        public static readonly AppError CuentaDuplicada =
            new(ErrorType.Conflict, "CCT_CUENTA_DUPLICADA", "El cliente ya tiene una cuenta corriente en esa moneda.");

        public static readonly AppError TieneDeuda =
            new(ErrorType.Business, "CCT_TIENE_DEUDA",
                "La cuenta corriente tiene deuda pendiente. No se puede dar de baja.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "CCT_REFERENCIA_INEXISTENTE", $"No existe {campo} con id {id}.");

        public static readonly AppError AutorizadoNoEncontrado =
            new(ErrorType.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO", "Autorizado no encontrado en la cuenta corriente.");

        public static readonly AppError AutorizadoEsTitular =
            new(ErrorType.Business, "CCT_AUTORIZADO_ES_TITULAR",
                "El titular no puede ser autorizado de su propia cuenta corriente.");

        public static readonly AppError AutorizadoDuplicado =
            new(ErrorType.Conflict, "CCT_AUTORIZADO_DUPLICADO", "El cliente ya está autorizado en esta cuenta corriente.");

        public static readonly AppError AutorizadoConDeuda =
            new(ErrorType.Business, "CCT_AUTORIZADO_CON_DEUDA",
                "El autorizado tiene deuda pendiente en la cuenta corriente. No se lo puede desvincular hasta que se cancele.");

        public static readonly AppError ConsumidorFinal =
            new(ErrorType.Business, "CCT_CONSUMIDOR_FINAL",
                "El cliente consumidor final no puede comprar con cuenta corriente.");

        public static readonly AppError CuentaInactiva =
            new(ErrorType.Business, "CCT_CUENTA_INACTIVA", "La cuenta corriente está inactiva: no se puede comprar con ella.");

        public static AppError CuentaDeOtraMoneda(string moneda) =>
            new(ErrorType.Business, "CCT_CUENTA_DE_OTRA_MONEDA", $"La cuenta corriente es en {moneda} y la venta es en otra moneda.");

        public static readonly AppError CompradorNoAutorizado =
            new(ErrorType.Business, "CCT_COMPRADOR_NO_AUTORIZADO",
                "El cliente no es el titular de la cuenta corriente ni un autorizado activo.");

        public static AppError LimiteSuperado(decimal exceso, decimal disponible) =>
            new(ErrorType.Business, "CCT_LIMITE_SUPERADO",
                string.Create(CultureInfo.GetCultureInfo("es-AR"), $"La compra pasa el límite de crédito por ${exceso:N2}. Disponible: ${disponible:N2}."));

        public static AppError CuotasExcesivas(int cuotas) =>
            new(ErrorType.Business, "CCT_CUOTAS_EXCESIVAS", $"El importe no alcanza para {cuotas} cuotas de al menos un centavo.");
    }

    public static class Envases
    {
        public static readonly AppError StockNegativo =
            new(ErrorType.Business, "ENV_STOCK_NEGATIVO", "No se permiten saldos negativos en el stock.");

        public static readonly AppError StockInsuficiente =
            new(ErrorType.Business, "ENV_STOCK_INSUFICIENTE", "Stock insuficiente. No se puede realizar la operación.");

        public static readonly AppError SaldoClienteAFavor =
            new(ErrorType.Business, "ENV_SALDO_A_FAVOR", "El cliente no puede quedar con envases a favor.");

        public static readonly AppError ClienteNoAdeuda =
            new(ErrorType.Business, "ENV_CLIENTE_NO_ADEUDA", "Stock insuficiente. El cliente no adeuda envases.");

        public static readonly AppError TipoMovimientoImpactoInvalido =
            new(ErrorType.Business, "ENV_TIPO_MOV_IMPACTO_INVALIDO", "No se pudo validar el impacto del tipo de movimiento.");

        public static readonly AppError EnvasesNoEncontrados =
            new(ErrorType.NotFound, "ENV_ENVASES_NO_ENCONTRADOS", "No se encontraron envases.");

        public static readonly AppError TiposMovimientoNoEncontrados =
            new(ErrorType.NotFound, "ENV_TIPOS_MOV_NO_ENCONTRADOS", "No se encontraron los tipos de movimiento kardex.");

        public static AppError EnvaseNoEncontrado(int id) =>
            new(ErrorType.NotFound, "ENV_NO_ENCONTRADO", $"El envase con el id {id} no existe.");

        public static AppError MovimientoNoEncontrado(int id) =>
            new(ErrorType.NotFound, "ENV_MOVIMIENTO_NO_ENCONTRADO", $"El movimiento con id {id} no existe en kardex.");

        public static AppError MovimientosClienteNoEncontrados(int idCliente) =>
            new(ErrorType.NotFound, "ENV_CLIENTE_SIN_MOVIMIENTOS",
                $"No se encontraron movimientos de envases del cliente con id {idCliente}.");

        public static AppError TipoMovimientoNoEncontrado(string id) =>
            new(ErrorType.NotFound, "ENV_TIPO_MOV_NO_ENCONTRADO", $"El tipo de movimiento con id {id} no existe.");

        public static readonly AppError CodigoDuplicado =
            new(ErrorType.Conflict, "ENV_CODIGO_DUPLICADO", "Ya existe un envase con ese código.");

        // Inexistente o dado de baja: para el usuario es lo mismo, no se puede usar.
        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "ENV_REFERENCIA_INEXISTENTE", $"No existe {campo} con id {id}.");

        public static readonly AppError ConStock =
            new(ErrorType.Business, "ENV_CON_STOCK", "El envase tiene stock en alguna sucursal. No se puede dar de baja.");

        public static readonly AppError AdeudadoPorClientes =
            new(ErrorType.Business, "ENV_ADEUDADO_POR_CLIENTES", "Hay clientes que adeudan este envase. No se puede dar de baja.");
    }

    public static class Articulos
    {
        public static readonly AppError NoEncontrado =
            new(ErrorType.NotFound, "ART_NO_ENCONTRADO", "Artículo no encontrado.");

        public static readonly AppError CodigoDuplicado =
            new(ErrorType.Conflict, "ART_CODIGO_DUPLICADO", "Ya existe un artículo con ese código.");

        // Código de barras, QR o interno: identifica a un solo artículo, porque el lector lo busca por ese valor.
        public static AppError CodigoBarrasDuplicado(string codigo) =>
            new(ErrorType.Conflict, "ART_CODIGO_BARRAS_DUPLICADO", $"El código '{codigo}' ya lo usa otro artículo.");

        // Mismo código que el anterior, para cuando lo frena el índice único y no se sabe cuál de los códigos chocó.
        public static readonly AppError CodigosBarrasEnUso =
            new(ErrorType.Conflict, "ART_CODIGO_BARRAS_DUPLICADO", "Uno de los códigos ya lo usa otro artículo.");

        public static AppError CodigoBarrasRepetido(string codigo) =>
            new(ErrorType.Validation, "ART_CODIGO_BARRAS_REPETIDO", $"El código '{codigo}' está cargado más de una vez.");

        // Inexistente o dado de baja: para el usuario es lo mismo, no se puede usar.
        public static AppError ReferenciaInexistente(string campo, string id) =>
            new(ErrorType.Validation, "ART_REFERENCIA_INEXISTENTE", $"No existe {campo} con id {id}.");

        public static AppError FilaInvalida(int id) =>
            new(ErrorType.Validation, "ART_FILA_INVALIDA", $"El código con id {id} no pertenece al artículo o está repetido.");

        public static readonly AppError ServicioControlaStock =
            new(ErrorType.Business, "ART_SERVICIO_CONTROLA_STOCK", "Un servicio no puede controlar stock.");

        public static readonly AppError SinIvaConAlicuota =
            new(ErrorType.Business, "ART_SIN_IVA_CON_ALICUOTA",
                "Un artículo exento o no gravado no lleva IVA: elegí la alícuota de 0 %.");

        // El stock y el kardex están en la unidad del artículo: cambiarla cambiaría el sentido de lo ya registrado.
        public static readonly AppError UnidadConMovimientos =
            new(ErrorType.Business, "ART_UNIDAD_CON_MOVIMIENTOS",
                "El artículo tiene movimientos de stock. No se le puede cambiar la unidad de medida.");

        public static readonly AppError DejarDeControlarConStock =
            new(ErrorType.Business, "ART_CONTROL_STOCK_CON_STOCK",
                "El artículo tiene stock en alguna sucursal. No puede dejar de controlar stock.");

        public static readonly AppError ConStock =
            new(ErrorType.Business, "ART_CON_STOCK", "El artículo tiene stock en alguna sucursal. No se puede dar de baja.");

        public static AppError StockInsuficiente(string codigo, string descripcion) =>
            new(ErrorType.Business, "ART_STOCK_INSUFICIENTE",
                $"Stock insuficiente de {codigo} - {descripcion}. No se puede realizar la operación.");

        public static readonly AppError MovimientoNoEncontrado =
            new(ErrorType.NotFound, "ART_MOVIMIENTO_NO_ENCONTRADO", "Movimiento de stock no encontrado.");

        public static readonly AppError MovimientoSinLineas =
            new(ErrorType.Validation, "ART_MOVIMIENTO_SIN_LINEAS", "El movimiento debe tener al menos un artículo.");

        // Una línea por artículo: dos líneas del mismo artículo suelen ser un error de carga.
        public static AppError ArticuloRepetido(int articuloId) =>
            new(ErrorType.Validation, "ART_ARTICULO_REPETIDO", $"El artículo con id {articuloId} está cargado más de una vez.");

        // A mano solo se cargan ajustes: una venta o una transferencia salen de su propio documento.
        public static AppError TipoAjusteInvalido(int tipoComprobanteId) =>
            new(ErrorType.Validation, "ART_TIPO_AJUSTE_INVALIDO",
                $"El tipo de comprobante {tipoComprobanteId} no es un ajuste de stock vigente.");

        public static AppError ArticuloInactivo(string codigo) =>
            new(ErrorType.Business, "ART_ARTICULO_INACTIVO", $"El artículo {codigo} está inactivo: no se puede vender ni mover su stock.");

        public static AppError NoControlaStock(string codigo) =>
            new(ErrorType.Business, "ART_NO_CONTROLA_STOCK", $"El artículo {codigo} no controla stock.");

        public static readonly AppError TransferenciaMismaSucursal =
            new(ErrorType.Validation, "ART_TRANSFERENCIA_MISMA_SUCURSAL",
                "La sucursal de origen y la de destino tienen que ser distintas.");
    }

    public static class Facturacion
    {
        public static readonly AppError CondicionVentaNoEncontrada =
            new(ErrorType.NotFound, "FAC_CONDICION_VENTA_NO_ENCONTRADA", "Condición de venta no encontrada.");

        public static readonly AppError MarcaTarjetaNoEncontrada =
            new(ErrorType.NotFound, "FAC_MARCA_TARJETA_NO_ENCONTRADA", "Marca de tarjeta no encontrada.");

        public static readonly AppError MarcaTarjetaEnUso =
            new(ErrorType.Conflict, "FAC_MARCA_TARJETA_EN_USO", "Ya existe una marca de tarjeta con esa descripción.");

        public static readonly AppError MarcaTarjetaConPlanes =
            new(ErrorType.Business, "FAC_MARCA_TARJETA_CON_PLANES",
                "La marca tiene planes de financiación. Dalos de baja primero, o desactivá la marca para que no se ofrezca más.");

        public static readonly AppError PlanNoEncontrado =
            new(ErrorType.NotFound, "FAC_PLAN_NO_ENCONTRADO", "Plan de financiación no encontrado.");

        public static readonly AppError PlanDescripcionEnUso =
            new(ErrorType.Conflict, "FAC_PLAN_DESCRIPCION_EN_USO", "Ya existe un plan de financiación con esa descripción.");

        // Cuenta también el inactivo: con dos no se sabría qué interés va al elegir las cuotas.
        public static readonly AppError PlanCuotasEnUso =
            new(ErrorType.Conflict, "FAC_PLAN_CUOTAS_EN_USO",
                "Ya hay un plan propio con esa cantidad de cuotas. Dalo de baja para cargar otro.");

        public static readonly AppError ComprobanteNoEncontrado =
            new(ErrorType.NotFound, "FAC_COMPROBANTE_NO_ENCONTRADO", "Comprobante no encontrado.");

        public static readonly AppError ClaveEmisionEnUso =
            new(ErrorType.Conflict, "FAC_CLAVE_EMISION_EN_USO",
                "Esa clave de emisión ya se usó para otra venta. Cada venta lleva una clave nueva.");

        public static readonly AppError ClienteInactivo =
            new(ErrorType.Business, "FAC_CLIENTE_INACTIVO", "El cliente está inactivo: no se le puede vender.");

        public static readonly AppError SucursalSinConsumidorFinal =
            new(ErrorType.Business, "FAC_SUCURSAL_SIN_CONSUMIDOR_FINAL",
                "La sucursal no tiene un cliente consumidor final asignado: elegí un cliente o asignale uno.");

        public static readonly AppError ConsumidorFinalNoCorresponde =
            new(ErrorType.Business, "FAC_CONSUMIDOR_FINAL_NO_CORRESPONDE",
                "Ese consumidor final no es el que tiene asignado la sucursal.");

        public static readonly AppError CuentaCorrienteRequerida =
            new(ErrorType.Business, "FAC_CUENTA_CORRIENTE_REQUERIDA",
                "Una venta a cuenta corriente lleva la cuenta, el importe a financiar y las cuotas.");

        public static readonly AppError CuentaCorrienteNoCorresponde =
            new(ErrorType.Business, "FAC_CUENTA_CORRIENTE_NO_CORRESPONDE",
                "Esa condición de venta no usa cuenta corriente. Para financiar en una cuenta, usá la condición Cuenta Corriente.");

        public static AppError PlanPropioInexistente(int cuotas) =>
            new(ErrorType.Business, "FAC_PLAN_PROPIO_INEXISTENTE", $"No hay un plan propio activo de {cuotas} cuotas.");

        public static readonly AppError CambioPrecioSinPermiso =
            new(ErrorType.Forbidden, "FAC_CAMBIO_PRECIO_SIN_PERMISO", "No tenés permiso para cambiar el precio ni dar un descuento.");

        // Lleva los dos importes: si cambió un precio mientras se cargaba la venta, así se ve cuál es el total nuevo.
        public static AppError PagosNoCoinciden(decimal cargado, decimal total) =>
            new(ErrorType.Business, "FAC_PAGOS_NO_COINCIDEN",
                string.Create(CultureInfo.GetCultureInfo("es-AR"), $"Lo cargado suma ${cargado:N2} y la venta es de ${total:N2}, sin contar intereses. Tienen que ser iguales."));

        public static readonly AppError ImporteExcesivo =
            new(ErrorType.Business, "FAC_IMPORTE_EXCESIVO", "El importe de la venta es demasiado grande. Revisá las cantidades y los precios.");

        public static readonly AppError ChequeNoDisponible =
            new(ErrorType.Business, "FAC_CHEQUE_NO_DISPONIBLE", "Todavía no se puede cobrar con cheque.");

        public static AppError PagoSinReferencia(string medioPago) =>
            new(ErrorType.Validation, "FAC_PAGO_SIN_REFERENCIA", $"El pago con {medioPago} lleva un número de referencia.");

        public static AppError PagoSinMarca(string medioPago) =>
            new(ErrorType.Validation, "FAC_PAGO_SIN_MARCA", $"El pago con {medioPago} lleva la marca de la tarjeta.");

        public static AppError PagoNoEsTarjeta(string medioPago) =>
            new(ErrorType.Validation, "FAC_PAGO_NO_ES_TARJETA", $"El pago con {medioPago} no lleva marca de tarjeta ni plan.");

        public static readonly AppError DebitoConPlan =
            new(ErrorType.Business, "FAC_DEBITO_CON_PLAN", "El débito se cobra en un pago: no lleva plan de financiación.");

        public static readonly AppError PlanDeOtraMarca =
            new(ErrorType.Business, "FAC_PLAN_DE_OTRA_MARCA", "El plan de financiación no es de esa marca de tarjeta.");

        public static readonly AppError ContadoFinanciado =
            new(ErrorType.Business, "FAC_CONTADO_FINANCIADO",
                "Contado es todo en un pago y sin interés. Para cobrar en cuotas, usá la condición Tarjeta.");

        public static readonly AppError TarjetaSinPlan =
            new(ErrorType.Business, "FAC_TARJETA_SIN_PLAN",
                "La condición Tarjeta lleva al menos un pago con tarjeta de crédito y su plan. Si es todo en un pago, usá Contado.");

        public static AppError ReceptorRequerido(decimal desde) =>
            new(ErrorType.Business, "FAC_RECEPTOR_REQUERIDO",
                string.Create(CultureInfo.GetCultureInfo("es-AR"), $"Desde ${desde:N0} hay que cargar el nombre y el DNI de quien compra."));

        public static readonly AppError ReceptorNoCorresponde =
            new(ErrorType.Business, "FAC_RECEPTOR_NO_CORRESPONDE",
                "El nombre y el DNI del comprador solo se cargan en una venta a consumidor final.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "FAC_REFERENCIA_INEXISTENTE", $"No existe {campo} vigente con id {id}.");
    }

    public static class ListasPrecio
    {
        public static readonly AppError NoEncontrada =
            new(ErrorType.NotFound, "LPR_LISTA_NO_ENCONTRADA", "Lista de precios no encontrada.");

        public static readonly AppError CodigoEnUso =
            new(ErrorType.Conflict, "LPR_LISTA_CODIGO_EN_USO", "Ya existe una lista de precios con ese código.");

        // Solo si dos usuarios marcan dos listas a la vez: lo normal es que la nueva le saque la marca a la anterior.
        public static readonly AppError PredeterminadaEnUso =
            new(ErrorType.Conflict, "LPR_PREDETERMINADA_EN_USO",
                "Otro usuario acaba de marcar otra lista como predeterminada de esa moneda. Recargá los datos e intentá de nuevo.");

        public static readonly AppError PredeterminadaInactiva =
            new(ErrorType.Business, "LPR_PREDETERMINADA_INACTIVA",
                "La lista predeterminada no puede estar inactiva. Marcá otra como predeterminada antes de desactivarla.");

        public static readonly AppError PredeterminadaConBaja =
            new(ErrorType.Business, "LPR_PREDETERMINADA_CON_BAJA",
                "La lista predeterminada no se puede dar de baja. Marcá otra como predeterminada antes.");

        public static readonly AppError ConClientes =
            new(ErrorType.Business, "LPR_LISTA_CON_CLIENTES",
                "Hay clientes con esa lista asignada. Quitásela antes, o desactivala para que no se use más.");

        public static readonly AppError PrecioNoEncontrado =
            new(ErrorType.NotFound, "LPR_PRECIO_NO_ENCONTRADO", "Ese precio no está en la lista. Recargá los datos e intentá de nuevo.");

        // Sin el artículo: lo frenó el índice único, porque otro usuario cargó el mismo precio en el mismo momento.
        public static readonly AppError PreciosDuplicados =
            new(ErrorType.Conflict, "LPR_PRECIO_DUPLICADO", "Otro usuario acaba de cargar uno de esos precios. Recargá los datos e intentá de nuevo.");

        public static readonly AppError ListaYaAsignada =
            new(ErrorType.Conflict, "LPR_LISTA_YA_ASIGNADA", "El cliente ya tiene esa lista de precios.");

        public static readonly AppError ListaNoAsignada =
            new(ErrorType.NotFound, "LPR_LISTA_NO_ASIGNADA", "El cliente no tiene esa lista de precios.");

        public static readonly AppError ListaRequerida =
            new(ErrorType.Business, "LPR_LISTA_REQUERIDA", "El cliente tiene varias listas de precio en esa moneda. Hay que elegir una.");

        public static readonly AppError ListaNoDisponible =
            new(ErrorType.Business, "LPR_LISTA_NO_DISPONIBLE",
                "Esa lista no está disponible para el cliente: no la tiene asignada, está inactiva o es de otra moneda.");

        public static AppError PrecioDuplicado(string articulo) =>
            new(ErrorType.Conflict, "LPR_PRECIO_DUPLICADO", $"El artículo {articulo} ya tiene precio en la lista.");

        public static AppError PrecioModificado(string articulo) =>
            new(ErrorType.Conflict, "LPR_PRECIO_MODIFICADO", $"Otro usuario modificó el precio del artículo {articulo}.");

        public static AppError ArticuloSinPrecio(string articulo) =>
            new(ErrorType.Business, "LPR_ARTICULO_SIN_PRECIO",
                $"El artículo {articulo} no tiene precio en la lista del cliente ni en la predeterminada: no se puede vender.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "LPR_REFERENCIA_INEXISTENTE", $"No existe {campo} vigente con id {id}.");
    }

    public static class Catalogos
    {
        public static readonly AppError SucursalNoEncontrada =
            new(ErrorType.NotFound, "CAT_SUCURSAL_NO_ENCONTRADA", "Sucursal no encontrada.");

        public static readonly AppError SucursalCodigoEnUso =
            new(ErrorType.Conflict, "CAT_SUCURSAL_CODIGO_EN_USO", "Ya existe una sucursal con ese código.");

        public static readonly AppError SucursalDescripcionEnUso =
            new(ErrorType.Conflict, "CAT_SUCURSAL_DESCRIPCION_EN_USO", "Ya existe una sucursal con esa descripción.");

        // También cuentan las sucursales dadas de baja: sus documentos siguen existiendo con ese prefijo.
        public static readonly AppError SucursalPrefijoEnUso =
            new(ErrorType.Conflict, "CAT_SUCURSAL_PREFIJO_EN_USO",
                "Ese prefijo ya lo usa o lo usó otra sucursal, y no se puede reutilizar.");

        public static readonly AppError SucursalPrefijoUsado =
            new(ErrorType.Business, "CAT_SUCURSAL_PREFIJO_USADO",
                "La sucursal ya numeró documentos con su prefijo: no se puede cambiar.");

        public static readonly AppError SucursalConStock =
            new(ErrorType.Business, "CAT_SUCURSAL_CON_STOCK",
                "La sucursal todavía tiene stock de artículos o de envases. Movelo antes de darla de baja.");

        public static readonly AppError PuntoVentaNoEncontrado =
            new(ErrorType.NotFound, "CAT_PUNTO_VENTA_NO_ENCONTRADO", "Punto de venta no encontrado.");

        // También cuentan los dados de baja: ARCA no deja volver a usar su número.
        public static readonly AppError PuntoVentaNumeroEnUso =
            new(ErrorType.Conflict, "CAT_PUNTO_VENTA_NUMERO_EN_USO",
                "Ese número ya lo tiene o lo tuvo otro punto de venta, y no se puede reutilizar.");

        public static readonly AppError PuntoVentaNumeroUsado =
            new(ErrorType.Business, "CAT_PUNTO_VENTA_NUMERO_USADO",
                "El punto de venta ya numeró comprobantes: su número no se puede cambiar.");

        public static readonly AppError PuntoVentaEnUso =
            new(ErrorType.Business, "CAT_PUNTO_VENTA_EN_USO",
                "Hay sucursales que facturan con ese punto de venta. Asignales otro antes de darlo de baja.");

        public static readonly AppError LocalidadNoEncontrada =
            new(ErrorType.NotFound, "CAT_LOCALIDAD_NO_ENCONTRADA", "Localidad no encontrada.");

        public static readonly AppError LocalidadDuplicada =
            new(ErrorType.Conflict, "CAT_LOCALIDAD_DUPLICADA", "Ya existe una localidad con ese nombre en la provincia.");

        public static readonly AppError LocalidadEnUso =
            new(ErrorType.Business, "CAT_LOCALIDAD_EN_USO",
                "Hay clientes con una dirección en esa localidad. Desactivala para que no se ofrezca más.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "CAT_REFERENCIA_INEXISTENTE", $"No existe {campo} vigente con id {id}.");
    }

    public static class Documentos
    {
        // El contador de la serie quedó por detrás de los documentos grabados (por ejemplo, lo cambiaron a mano).
        // No se saltea el número solo: un hueco o un salto en la numeración tiene que revisarlo una persona.
        public static AppError NumeroEnUso(string encabezado, long numero) =>
            new(ErrorType.Conflict, "DOC_NUMERO_EN_USO",
                $"El número {encabezado}-{numero} ya está usado por otro documento del mismo tipo: la numeración está desincronizada. Avisá al administrador.");

        // Lo mismo en la numeración fiscal, pero también si el contador quedó adelantado: ARCA no admite huecos.
        public static AppError NumeracionDesincronizada(string encabezado, long numero, long ultimo) =>
            new(ErrorType.Conflict, "DOC_NUMERACION_DESINCRONIZADA",
                $"El próximo comprobante sería el {encabezado}-{numero}, pero el último emitido de ese tipo es el {encabezado}-{ultimo}: la numeración está desincronizada. Avisá al administrador.");

        public static AppError FechaAnterior(string encabezado, long ultimo, DateOnly fecha) =>
            new(ErrorType.Business, "DOC_FECHA_ANTERIOR",
                $"La fecha no puede ser anterior a la del último comprobante emitido de ese tipo ({encabezado}-{ultimo}, del {fecha:dd/MM/yyyy}).");

        public static readonly AppError FechaFutura =
            new(ErrorType.Business, "DOC_FECHA_FUTURA",
                "La fecha de un comprobante fiscal no puede ser posterior a la de hoy.");

        public static readonly AppError SucursalSinPuntoVenta =
            new(ErrorType.Business, "DOC_SUCURSAL_SIN_PUNTO_VENTA",
                "La sucursal no tiene un punto de venta asignado: no puede emitir comprobantes fiscales.");

        public static AppError PuntoVentaInactivo(short numero) =>
            new(ErrorType.Business, "DOC_PUNTO_VENTA_INACTIVO",
                $"El punto de venta {numero:0000} está inactivo: no puede emitir comprobantes fiscales.");
    }

    public static class Seguridad
    {
        public static readonly AppError UsuarioNoEncontrado =
            new(ErrorType.NotFound, "SEG_USUARIO_NO_ENCONTRADO", "Usuario no encontrado.");

        // Único para siempre: el nombre de un usuario dado de baja tampoco se reutiliza.
        public static readonly AppError NombreUsuarioEnUso =
            new(ErrorType.Conflict, "SEG_NOMBRE_USUARIO_EN_USO",
                "Ese nombre de usuario ya existe o lo tuvo un usuario dado de baja. Elegí otro.");

        public static readonly AppError EmailEnUso =
            new(ErrorType.Conflict, "SEG_EMAIL_EN_USO", "Ese email ya lo tiene otro usuario.");

        public static readonly AppError UsuarioSistema =
            new(ErrorType.Business, "SEG_USUARIO_SISTEMA", "El usuario del sistema no se puede modificar ni dar de baja.");

        public static readonly AppError AutoBaja =
            new(ErrorType.Business, "SEG_AUTOBAJA", "Un usuario no puede desactivarse ni darse de baja a sí mismo.");

        public static AppError ClaveLongitud(int minima, int maxima) =>
            new(ErrorType.Validation, "SEG_CLAVE_LONGITUD", $"La clave tiene que tener entre {minima} y {maxima} caracteres.");

        public static readonly AppError ClaveContieneUsuario =
            new(ErrorType.Validation, "SEG_CLAVE_CONTIENE_USUARIO", "La clave no puede contener el nombre de usuario.");

        public static readonly AppError ClaveIgualActual =
            new(ErrorType.Validation, "SEG_CLAVE_IGUAL_ACTUAL", "La clave nueva tiene que ser distinta de la actual.");

        // 422 y no 401: el token sigue valiendo, lo que está mal es el dato que se tipeó.
        public static readonly AppError ClaveActualIncorrecta =
            new(ErrorType.Business, "SEG_CLAVE_ACTUAL_INCORRECTA", "La clave actual es incorrecta.");

        public static readonly AppError DebeCambiarClave =
            new(ErrorType.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE", "Tenés que cambiar la clave temporal antes de seguir.");

        public static readonly AppError SinPermiso =
            new(ErrorType.Forbidden, "SEG_SIN_PERMISO", "No tenés permiso para esta operación.");

        // El mismo para usuario inexistente, clave incorrecta e inactivo: no revela qué usuarios existen.
        public static readonly AppError CredencialesInvalidas =
            new(ErrorType.Unauthorized, "SEG_CREDENCIALES_INVALIDAS", "Usuario o clave incorrectos.");

        public static AppError UsuarioBloqueado(int minutos) =>
            new(ErrorType.Unauthorized, "SEG_USUARIO_BLOQUEADO",
                $"Usuario bloqueado por intentos fallidos. Probá de nuevo en {minutos} {(minutos == 1 ? "minuto" : "minutos")}.");

        public static readonly AppError SesionInvalida =
            new(ErrorType.Unauthorized, "SEG_SESION_INVALIDA", "La sesión venció o se cerró. Iniciá sesión de nuevo.");

        public static readonly AppError DemasiadosIntentos =
            new(ErrorType.TooManyRequests, "SEG_DEMASIADOS_INTENTOS", "Demasiados intentos de ingreso. Esperá un minuto y probá de nuevo.");

        public static readonly AppError UltimoAdministrador =
            new(ErrorType.Business, "SEG_ULTIMO_ADMINISTRADOR",
                "El cambio dejaría al sistema sin ningún administrador activo. Tiene que quedar al menos uno.");

        // crear-admin es solo para el primero: los demás se crean desde el sistema con ese administrador.
        public static readonly AppError AdministradorExistente =
            new(ErrorType.Conflict, "SEG_ADMINISTRADOR_EXISTENTE",
                "Ya hay un administrador activo. Creá los usuarios desde el sistema; si nadie puede ingresar, usá resetear-clave.");

        public static readonly AppError GrupoAdministradoresNoDisponible =
            new(ErrorType.Business, "SEG_GRUPO_ADMINISTRADORES_NO_DISPONIBLE",
                "El grupo ADMINISTRADORES no existe, está inactivo o no tiene el permiso USUARIOS_ADMINISTRAR.");

        public static AppError ReferenciaInexistente(string campo, int id) =>
            new(ErrorType.Validation, "SEG_REFERENCIA_INEXISTENTE", $"No existe {campo} vigente con id {id}.");

        public static AppError GrupoRepetido(int grupoId) =>
            new(ErrorType.Validation, "SEG_GRUPO_REPETIDO", $"El grupo con id {grupoId} está cargado más de una vez.");

        public static AppError PermisoRepetido(int permisoId) =>
            new(ErrorType.Validation, "SEG_PERMISO_REPETIDO", $"El permiso con id {permisoId} está cargado más de una vez.");

        public static readonly AppError GrupoNoEncontrado =
            new(ErrorType.NotFound, "SEG_GRUPO_NO_ENCONTRADO", "Grupo no encontrado.");

        public static readonly AppError GrupoCodigoEnUso =
            new(ErrorType.Conflict, "SEG_GRUPO_CODIGO_EN_USO", "Ya existe un grupo con ese código.");

        public static readonly AppError GrupoNombreEnUso =
            new(ErrorType.Conflict, "SEG_GRUPO_NOMBRE_EN_USO", "Ya existe un grupo con ese nombre.");

        // Así nadie pierde permisos sin darse cuenta: primero se saca a los usuarios del grupo.
        public static readonly AppError GrupoConUsuarios =
            new(ErrorType.Business, "SEG_GRUPO_CON_USUARIOS",
                "El grupo todavía tiene usuarios. Sacalos del grupo antes de darlo de baja.");
    }
}
