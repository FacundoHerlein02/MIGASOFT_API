namespace BizFacturacion.Commands;

/// <summary>Cambio del descuento de una condición de venta. Lo demás solo cambia por script.</summary>
public sealed record ModificacionCondicionVentaCommand(int UserId, int Id, decimal DescuentoPorcentaje, byte[] RowVersion);
