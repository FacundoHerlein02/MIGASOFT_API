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
}
