namespace BizFacturacion.Commands;

/// <summary>Alta de un plan. Sin MarcaTarjetaId es un plan propio, para cuenta corriente.</summary>
public sealed record AltaPlanFinanciacionCommand(
    int UserId, string Descripcion, int? MarcaTarjetaId, short CantidadCuotas, decimal Coeficiente);
