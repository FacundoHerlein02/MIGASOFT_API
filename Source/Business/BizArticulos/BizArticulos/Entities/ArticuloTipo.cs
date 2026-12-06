namespace BizArticulos.Entities;

/// <summary>Clasificación del artículo. El Id es fijo (no lo genera la base) porque el dominio decide reglas según el tipo.</summary>
public class ArticuloTipo
{
    public required string Id { get; init; }

    public required string Descripcion { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
