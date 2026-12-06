namespace BizDocumentos.Entities;

/// <summary>
/// Serie de numeración con su contador. Fiscal: punto de venta de ARCA, sin sucursal. Interna: prefijo de la
/// sucursal, una serie por tipo de documento y sucursal.
/// </summary>
public class SecuenciaNumerica
{
    public int Id { get; init; }

    public short ObjetoId { get; init; }

    public int? TipoComprobanteId { get; init; }

    public int? SucursalId { get; init; }

    public short Anio { get; init; }

    public short? PuntoVenta { get; init; }

    public string? Prefijo { get; init; }

    public long UltimoNumero { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
