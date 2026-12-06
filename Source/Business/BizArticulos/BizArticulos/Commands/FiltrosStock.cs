namespace BizArticulos.Commands;

/// <summary>Consulta de stock. Sin filtros trae todas las sucursales y artículos vigentes, de a una página.</summary>
public sealed record FiltroStock(int? SucursalId, int? ArticuloId, int NumeroPagina, int TamanioPagina);

/// <summary>Consulta del kardex. Desde y Hasta son días completos e inclusivos.</summary>
public sealed record FiltroKardex(
    int? ArticuloId, int? SucursalId, DateOnly? Desde, DateOnly? Hasta, int? TipoComprobanteId, int NumeroPagina, int TamanioPagina);
