namespace ApiWeb.Contracts.Seguridad;

/// <summary>Grupo con sus permisos y cuántos usuarios tiene.</summary>
public sealed record GrupoDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
    public required string? Descripcion { get; init; }
    public required bool Activo { get; init; }
    public required IReadOnlyList<PermisoDTO> Permisos { get; init; }

    /// <summary>Con usuarios no se puede dar de baja.</summary>
    public required int CantidadUsuarios { get; init; }

    /// <summary>Versión del grupo (base64 en el JSON). La UI la devuelve sin tocar en el PUT y en el DELETE.</summary>
    public required byte[] RowVersion { get; init; }
}
