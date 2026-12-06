namespace BizDocumentos.Commands;

/// <summary>
/// Pedido de un documento nuevo con numeración interna. ObjetoCodigo dice qué serie usa (ver ObjetosSecuencia).
/// La serie se busca o se crea sola con el prefijo de la sucursal.
/// </summary>
public sealed record EmisionDocumento(
    int UserId,
    string ObjetoCodigo,
    int TipoComprobanteId,
    int SucursalId,
    DateOnly Fecha,
    string? Observaciones,
    int? DocumentoOrigenId = null);
