namespace ApiWeb.Contracts.Seguridad;

/// <summary>Un permiso del catálogo.</summary>
public sealed record PermisoDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }

    /// <summary>Agrupa los permisos en la pantalla.</summary>
    public required string Modulo { get; init; }
}
