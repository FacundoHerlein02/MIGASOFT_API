using ApiWeb.Contracts.CuentasCorrientes;
using BizCuentasCorrientes.QueryResults;

namespace ApiWeb.Presenters.CuentasCorrientes;

/// <summary>Traduce los autorizados al contrato JSON. Funciones puras que usa el controller, igual que CuentaCorrientePresenter.</summary>
public static class AutorizadoPresenter
{
    public static AutorizadoDTO Present(AutorizadoDetalle detalle) => new()
    {
        Id = detalle.Id,
        CuentaCorrienteId = detalle.CuentaCorrienteId,
        ClienteId = detalle.ClienteId,
        ClienteCodigo = detalle.ClienteCodigo,
        ClienteRazonSocial = detalle.ClienteRazonSocial,
        ClienteCUIT = detalle.ClienteCUIT,
        Observaciones = detalle.Observaciones,
        Activo = detalle.Activo,
        Deuda = detalle.Deuda,
        RowVersion = detalle.RowVersion
    };

    public static IReadOnlyList<AutorizadoDTO> PresentLista(IReadOnlyList<AutorizadoDetalle> autorizados) =>
        [.. autorizados.Select(Present)];
}
