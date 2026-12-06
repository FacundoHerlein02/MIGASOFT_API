namespace BizArticulos.QueryResults;

/// <summary>Un documento de stock con sus líneas de kardex, para verlo después de emitirlo.</summary>
public sealed record MovimientoStockDetalle(
    int Id,
    int TipoComprobanteId,
    string TipoCodigo,
    string TipoDescripcion,
    string Impacto,
    int SucursalId,
    string SucursalDescripcion,
    string Prefijo,
    long Numero,
    DateOnly Fecha,
    string? Observaciones,
    bool Anulado,
    IReadOnlyList<LineaMovimientoStock> Lineas);

/// <summary>Una línea del movimiento, con los datos del artículo para mostrarla.</summary>
public sealed record LineaMovimientoStock(
    short Linea, int ArticuloId, string ArticuloCodigo, string ArticuloDescripcion, string UnidadMedidaSimbolo, decimal Cantidad);
