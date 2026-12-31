namespace BizFacturacion.Entities;

/// <summary>Marca de tarjeta con la que se puede cobrar. Agrupa los planes de cuotas que ofrece.</summary>
public class MarcaTarjeta
{
    public int Id { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>Inactiva no se ofrece para cobrar, y sus planes tampoco.</summary>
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
