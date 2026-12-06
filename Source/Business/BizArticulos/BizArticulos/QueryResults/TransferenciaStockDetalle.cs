namespace BizArticulos.QueryResults;

/// <summary>Los dos documentos de una transferencia: la salida (TRS) del origen y la entrada (TRE) del destino.</summary>
public sealed record TransferenciaStockDetalle(MovimientoStockDetalle Salida, MovimientoStockDetalle Entrada);
