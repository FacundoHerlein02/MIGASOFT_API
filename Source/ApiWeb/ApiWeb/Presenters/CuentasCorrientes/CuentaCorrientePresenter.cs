using ApiWeb.Contracts.CuentasCorrientes;
using BizCuentasCorrientes.QueryResults;

namespace ApiWeb.Presenters.CuentasCorrientes;

/// <summary>
/// Traduce los resultados de cuenta corriente al contrato JSON. Funciones puras que usa el controller,
/// igual que ClienteDetallePresenter.
/// </summary>
public static class CuentaCorrientePresenter
{
    public static CuentaCorrienteDetalleDTO Present(CuentaCorrienteDetalle detalle) => new()
    {
        Id = detalle.Id,
        ClienteId = detalle.ClienteId,
        ClienteCodigo = detalle.ClienteCodigo,
        ClienteRazonSocial = detalle.ClienteRazonSocial,
        ClienteCUIT = detalle.ClienteCUIT,
        MonedaId = detalle.MonedaId,
        MonedaCodigo = detalle.MonedaCodigo,
        MonedaDescripcion = detalle.MonedaDescripcion,
        LimiteCredito = detalle.LimiteCredito,
        Observaciones = detalle.Observaciones,
        Activo = detalle.Activo,
        Deuda = detalle.Deuda,
        Disponible = detalle.Disponible,
        RowVersion = detalle.RowVersion
    };

    public static IReadOnlyList<CuentaCorrienteDetalleDTO> PresentLista(IReadOnlyList<CuentaCorrienteDetalle> cuentas) =>
        [.. cuentas.Select(Present)];

    public static IReadOnlyList<ClienteSinCuentaDTO> PresentClientes(IReadOnlyList<ClienteSinCuenta> clientes) =>
        [.. clientes.Select(c => new ClienteSinCuentaDTO
        {
            Id = c.Id,
            Codigo = c.Codigo,
            RazonSocial = c.RazonSocial,
            CUIT = c.CUIT
        })];
}
