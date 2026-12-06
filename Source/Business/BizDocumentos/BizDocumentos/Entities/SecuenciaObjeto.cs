namespace BizDocumentos.Entities;

/// <summary>Qué se numera (comprobantes, movimientos de stock, asientos...) y con qué reglas de serie.</summary>
public class SecuenciaObjeto
{
    public short Id { get; init; }

    public required string Codigo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Si es true, las series de este objeto se reinician por año.</summary>
    public bool CortaPorAnio { get; init; }

    /// <summary>Si es true, la serie exige punto de venta (documento fiscal).</summary>
    public bool RequierePuntoVenta { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
