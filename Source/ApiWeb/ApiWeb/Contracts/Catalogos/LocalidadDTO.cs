namespace ApiWeb.Contracts.Catalogos;

/// <summary>Localidad de una provincia. Inactiva no se ofrece para direcciones nuevas.</summary>
public sealed record LocalidadDTO
{
    public required int Id { get; init; }
    public required int ProvinciaId { get; init; }
    public required string Nombre { get; init; }
    public required bool Activo { get; init; }

    /// <summary>Se devuelve tal cual al modificarla o darla de baja.</summary>
    public required byte[] RowVersion { get; init; }
}
