namespace BizArticulos.Commands;

/// <summary>Transferencia de mercadería de una sucursal a otra. La fecha es la de hoy y es inmediata (sin tránsito).</summary>
public sealed record TransferenciaStockCommand(
    int UserId, int SucursalOrigenId, int SucursalDestinoId, string? Observaciones, IReadOnlyList<LineaStock> Lineas);
