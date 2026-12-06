namespace BizArticulos.QueryResults;

/// <summary>
/// Una fila del kardex con el documento que la originó. El documento es interno (Prefijo) o fiscal (PuntoVenta):
/// las ventas van a llegar con punto de venta.
/// </summary>
public sealed record MovimientoKardex(
    int Id,
    int DocumentoId,
    string TipoCodigo,
    string? Prefijo,
    short? PuntoVenta,
    long Numero,
    bool Anulado,
    DateTime FechaMovimiento,
    int SucursalId,
    string SucursalDescripcion,
    int ArticuloId,
    string ArticuloCodigo,
    string ArticuloDescripcion,
    string Impacto,
    decimal Cantidad);
