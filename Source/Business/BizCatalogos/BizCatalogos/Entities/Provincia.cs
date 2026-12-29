namespace BizCatalogos.Entities;

public class Provincia
{
    public int Id { get; init; }

    public required string Codigo { get; init; }

    public required string Nombre { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
