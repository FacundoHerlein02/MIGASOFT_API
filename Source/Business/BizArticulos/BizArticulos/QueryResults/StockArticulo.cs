namespace BizArticulos.QueryResults;

/// <summary>El stock de un artículo en una sucursal, en su unidad base.</summary>
public sealed record StockArticulo(
    int SucursalId, string SucursalDescripcion, int ArticuloId, string ArticuloCodigo, string ArticuloDescripcion,
    string UnidadMedidaSimbolo, decimal Stock);
