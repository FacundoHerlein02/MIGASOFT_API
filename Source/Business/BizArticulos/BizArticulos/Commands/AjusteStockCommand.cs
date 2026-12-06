namespace BizArticulos.Commands;

/// <summary>Ajuste manual de stock (ingreso, egreso o merma) en una sucursal. La fecha es la de hoy.</summary>
public sealed record AjusteStockCommand(
    int UserId, int TipoComprobanteId, int SucursalId, string? Observaciones, IReadOnlyList<LineaStock> Lineas);
