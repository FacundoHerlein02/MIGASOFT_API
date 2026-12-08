using BizCuentasCorrientes.Commands;

namespace ApiWeb.Contracts.CuentasCorrientes;

/// <summary>Traduce los requests de cuenta corriente a los comandos de los casos de uso.</summary>
public static class CuentaCorrienteRequestExtensions
{
    public static AltaCuentaCorrienteCommand ToCommand(this AddCuentaCorrienteRequest request, int usuarioId) => new(
        usuarioId, request.ClienteId, request.MonedaId, request.LimiteCredito, request.Observaciones);

    /// <summary>El Id de la cuenta viene de la ruta, no del body.</summary>
    public static ModificacionCuentaCorrienteCommand ToCommand(this UpdateCuentaCorrienteRequest request, int usuarioId, int cuentaId) => new(
        usuarioId, cuentaId, request.RowVersion, request.LimiteCredito, request.Observaciones, request.Activo);
}
