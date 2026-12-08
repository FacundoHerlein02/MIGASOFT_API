using BizCuentasCorrientes.Commands;

namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Traduce los requests de autorizados a los comandos de los casos de uso. La cuenta y el Id vienen de la ruta.</summary>
public static class AutorizadoRequestExtensions
{
    public static AltaAutorizadoCommand ToCommand(this AddAutorizadoRequest request, int usuarioId, int cuentaId) => new(
        usuarioId, cuentaId, request.ClienteId, request.Observaciones);

    public static ModificacionAutorizadoCommand ToCommand(this UpdateAutorizadoRequest request, int usuarioId, int cuentaId, int id) => new(
        usuarioId, cuentaId, id, request.RowVersion, request.Observaciones, request.Activo);
}
