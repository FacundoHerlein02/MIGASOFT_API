namespace ApiWeb.Contracts.Articulos;

/// <summary>Stock de un artículo en una sucursal, en su unidad base.</summary>
public sealed record StockArticuloDTO
{
    public required int SucursalId { get; init; }
    public required string SucursalDescripcion { get; init; }
    public required int ArticuloId { get; init; }
    public required string ArticuloCodigo { get; init; }
    public required string ArticuloDescripcion { get; init; }
    public required string UnidadMedidaSimbolo { get; init; }
    public required decimal Stock { get; init; }
}

/// <summary>Una fila del kardex. El documento trae Prefijo (interno) o PuntoVenta (fiscal). Impacto: S suma, R resta.</summary>
public sealed record MovimientoKardexDTO
{
    public required int Id { get; init; }
    public required int DocumentoId { get; init; }
    public required string TipoCodigo { get; init; }
    public required string? Prefijo { get; init; }
    public required short? PuntoVenta { get; init; }
    public required long Numero { get; init; }
    public required bool Anulado { get; init; }
    public required DateTime FechaMovimiento { get; init; }
    public required int SucursalId { get; init; }
    public required string SucursalDescripcion { get; init; }
    public required int ArticuloId { get; init; }
    public required string ArticuloCodigo { get; init; }
    public required string ArticuloDescripcion { get; init; }
    public required string Impacto { get; init; }
    public required decimal Cantidad { get; init; }
}
