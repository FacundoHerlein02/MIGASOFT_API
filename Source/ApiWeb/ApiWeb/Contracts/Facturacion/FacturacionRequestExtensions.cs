using BizFacturacion.Commands;

namespace ApiWeb.Contracts.Facturacion;

/// <summary>
/// Traduce los requests de facturación a los comandos de los casos de uso. El Id viene de la ruta, y el validador ya
/// exigió los campos obligatorios.
/// </summary>
public static class FacturacionRequestExtensions
{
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
