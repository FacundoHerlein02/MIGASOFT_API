namespace BizDocumentos.Commands;

/// <summary>
/// Pedido de un documento nuevo. ObjetoCodigo dice qué se numera (ver ObjetosSecuencia) y, con eso, si la serie es
/// interna o fiscal. La serie se busca o se crea sola con el prefijo o el punto de venta de la sucursal.
/// </summary>
public sealed record EmisionDocumento(
    int UserId,
    string ObjetoCodigo,
    int TipoComprobanteId,
    int SucursalId,
    DateOnly Fecha,
    string? Observaciones,
    int? DocumentoOrigenId = null);
