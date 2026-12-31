namespace BizCatalogos.Entities;

public class Localidad
{
    public int Id { get; init; }

    public int ProvinciaId { get; init; }

    public required string Nombre { get; init; }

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
