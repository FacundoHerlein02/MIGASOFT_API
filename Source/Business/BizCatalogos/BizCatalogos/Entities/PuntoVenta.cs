namespace BizCatalogos.Entities;

/// <summary>
/// Punto de venta habilitado en ARCA. Numera los comprobantes fiscales, con un contador por tipo. Cada sucursal indica
/// cuál usa, y varias pueden compartirlo.
/// </summary>
public class PuntoVenta
{
    public int Id { get; init; }

    /// <summary>El número dado de alta en ARCA. Único para siempre, y fijo desde que numeró un comprobante.</summary>
    public short Numero { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Inactivo no emite: las sucursales que lo usan no pueden facturar hasta reactivarlo o cambiarlo.</summary>
    public bool Activo { get; init; }

    /// <summary>Versión de la fila: cambia sola con cada modificación.</summary>
    public byte[] RowVersion { get; init; } = [];

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
