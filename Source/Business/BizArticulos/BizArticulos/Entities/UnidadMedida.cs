namespace BizArticulos.Entities;

/// <summary>Unidad en la que se mide un artículo (p. ej. Kilogramo, KG). El stock y el precio van en esta unidad.</summary>
public class UnidadMedida
{
    public int Id { get; init; }

    public required string Descripcion { get; init; }

    public required string Simbolo { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
