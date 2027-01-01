using BizFacturacion.Commands;

namespace ApiWeb.Contracts.Facturacion;

/// <summary>
/// Traduce los requests de facturación a los comandos de los casos de uso. El Id viene de la ruta, y el validador ya
/// exigió los campos obligatorios.
/// </summary>
public static class FacturacionRequestExtensions
{
    /// <summary>puedeCambiarPrecio sale de los permisos de la sesión, nunca del request.</summary>
    public static AltaFacturaCommand ToCommand(this AddFacturaRequest request, int usuarioId, bool puedeCambiarPrecio) => new(
        usuarioId,
        request.ClaveEmision,
        request.SucursalId,
        request.ClienteId,
        request.ListaPrecioId,
        request.CondicionVentaId,
        request.Observaciones,
        request.Receptor is { } receptor ? new DatosReceptor(receptor.Nombre, receptor.Dni) : null,
        [.. request.Lineas.Select(l => new LineaVenta(l.ArticuloId, l.Cantidad, l.PrecioUnitario, l.DescuentoPorcentaje))],
        [.. request.Pagos.Select(p => new PagoVenta(
            p.TipoMedioPagoId, p.Importe, p.MarcaTarjetaId, p.PlanFinanciacionId, p.NumeroReferencia))],
        request.CuentaCorriente is { } cuenta
            ? new VentaCuentaCorriente(cuenta.CuentaCorrienteId, cuenta.Importe, (short)cuenta.CantidadCuotas)
            : null,
        puedeCambiarPrecio);

    public static ModificacionCondicionVentaCommand ToCommand(this UpdateCondicionVentaRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.DescuentoPorcentaje!.Value, request.RowVersion);

    public static AltaMarcaTarjetaCommand ToCommand(this AddMarcaTarjetaRequest request, int usuarioId) => new(
        usuarioId, request.Descripcion);

    public static ModificacionMarcaTarjetaCommand ToCommand(this UpdateMarcaTarjetaRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Descripcion, request.Activo!.Value, request.RowVersion);

    public static AltaPlanFinanciacionCommand ToCommand(this AddPlanFinanciacionRequest request, int usuarioId) => new(
        usuarioId, request.Descripcion, request.MarcaTarjetaId, (short)request.CantidadCuotas, request.Coeficiente!.Value);

    public static ModificacionPlanFinanciacionCommand ToCommand(this UpdatePlanFinanciacionRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Descripcion, request.Activo!.Value, request.RowVersion);
}
