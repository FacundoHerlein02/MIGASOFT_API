using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Results
{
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
        }
    }
}
