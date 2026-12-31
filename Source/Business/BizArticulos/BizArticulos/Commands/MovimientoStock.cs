namespace BizArticulos.Commands;

/// <summary>
/// Lo que registra el kardex por un documento: en qué sucursal, si suma o resta (ImpactosStock) y sus líneas.
/// FechaMovimiento es la hora local del movimiento.
/// </summary>
public sealed record MovimientoStock(
    int DocumentoId, int SucursalId, string Impacto, DateTime FechaMovimiento, IReadOnlyList<LineaStock> Lineas);

/// <summary>
/// Una línea: cantidad en la unidad base del artículo, siempre positiva (el signo lo da el impacto). Renglon es el del
/// documento que la originó; sin él se numeran en el orden en que vienen.
/// </summary>
public sealed record LineaStock(int ArticuloId, decimal Cantidad, short? Renglon = null);
