namespace BizDocumentos.Entities;

/// <summary>
/// Cabecera común de todo documento: comprobantes de clientes, movimientos de stock y, a futuro, comprobantes de
/// proveedores. Lo propio de cada familia vive en su entidad hija, que comparte el mismo <see cref="Id"/>.
/// Su identidad (tipo + punto de venta o prefijo + número) es única para siempre.
/// </summary>
public class Documento
{
    public int Id { get; init; }

    public int TipoComprobanteId { get; init; }

    public int SecuenciaNumericaId { get; init; }

    public int SucursalId { get; init; }

    /// <summary>Punto de venta de ARCA (documento fiscal). Excluyente con <see cref="Prefijo"/>.</summary>
    public short? PuntoVenta { get; init; }

    /// <summary>Prefijo de la sucursal (documento interno), congelado al emitir. Excluyente con <see cref="PuntoVenta"/>.</summary>
    public string? Prefijo { get; init; }

    /// <summary>Año de la serie, congelado al emitir: 0 si el objeto no corta por año. Es parte de la identidad.</summary>
    public short Anio { get; init; }

    public long Numero { get; init; }

    public DateOnly Fecha { get; init; }

    /// <summary>Documento que lo origina: la factura de una NC, la salida de una entrada de transferencia.</summary>
    public int? DocumentoOrigenId { get; init; }

    public string? Observaciones { get; init; }

    public bool Anulado { get; init; }

    public string? MotivoAnulacion { get; init; }

    public int? AnuladoUserId { get; init; }

    public DateTime? AnuladoDateUtc { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
