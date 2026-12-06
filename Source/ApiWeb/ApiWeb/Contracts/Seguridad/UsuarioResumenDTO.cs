namespace ApiWeb.Contracts.Seguridad;

/// <summary>Renglón de la búsqueda de usuarios.</summary>
public sealed record UsuarioResumenDTO
{
    public required int Id { get; init; }
    public required string NombreUsuario { get; init; }
    public required string Nombre { get; init; }
    public required string Apellido { get; init; }
    public required bool Activo { get; init; }
}
