namespace BizClientes.Entities;

public class TipoContacto
{
    public int Id { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Cómo se valida y normaliza el valor del contacto. Ver <c>Domain/FormatoContacto</c>.</summary>
    public required string Formato { get; init; }

    public bool Activo { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }

    public int? UpdatedUserId { get; init; }

    public DateTime? UpdatedDateUtc { get; init; }

    public bool IsDeleted { get; init; }

    public int? DeletedUserId { get; init; }

    public DateTime? DeletedDateUtc { get; init; }
}
