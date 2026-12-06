namespace ApiWeb.Contracts.Articulos;

/// <summary>Un documento de stock con sus líneas. Impacto: S suma stock, R resta.</summary>
public sealed record MovimientoStockDTO
{
    public required int Id { get; init; }
    public required int TipoComprobanteId { get; init; }
    public required string TipoCodigo { get; init; }
    public required string TipoDescripcion { get; init; }
    public required string Impacto { get; init; }
    public required int SucursalId { get; init; }
    public required string SucursalDescripcion { get; init; }
    public required string Prefijo { get; init; }
    public required long Numero { get; init; }
    public required DateOnly Fecha { get; init; }
    public required string? Observaciones { get; init; }
    public required bool Anulado { get; init; }
    public required IReadOnlyList<LineaMovimientoStockDTO> Lineas { get; init; }
}

/// <summary>Los dos documentos de una transferencia: la salida del origen (TRS) y la entrada del destino (TRE).</summary>
public sealed record TransferenciaStockDTO
{
    public required MovimientoStockDTO Salida { get; init; }
    public required MovimientoStockDTO Entrada { get; init; }
}

public sealed record LineaMovimientoStockDTO
{
    public required short Linea { get; init; }
    public required int ArticuloId { get; init; }
    public required string ArticuloCodigo { get; init; }
    public required string ArticuloDescripcion { get; init; }
    public required string UnidadMedidaSimbolo { get; init; }
    public required decimal Cantidad { get; init; }
}

/// <summary>Un tipo de ajuste que se puede cargar a mano. ImpactoStock: S suma, R resta.</summary>
public sealed record TipoAjusteStockDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string ImpactoStock { get; init; }
}
