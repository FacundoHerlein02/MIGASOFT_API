namespace BizArticulos.Entities;

/// <summary>
/// Movimiento de stock de un artículo, siempre originado por un renglón de un documento. Solo inserción.
/// El origen (venta, ajuste, transferencia...) sale del tipo del documento.
/// </summary>
public class ArticuloKardex
{
    public int Id { get; init; }

    public int DocumentoId { get; init; }

    /// <summary>Renglón del documento que generó el movimiento.</summary>
    public short DocumentoLinea { get; init; }

    public int ArticuloId { get; init; }

    public int SucursalId { get; init; }

    /// <summary>'S' suma, 'R' resta. Congelado del tipo de comprobante al registrar.</summary>
    public required string Impacto { get; init; }

    public DateTime FechaMovimiento { get; init; }

    /// <summary>En la unidad base del artículo. Siempre positiva: el signo lo da <see cref="Impacto"/>.</summary>
    public decimal Cantidad { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
