namespace ApiWeb.Contracts.Seguridad;

/// <summary>El usuario de la sesión con sus permisos efectivos (la UI los usa para el menú y los botones).</summary>
public sealed record UsuarioSesionDTO
{
    public required int Id { get; init; }
    public required string NombreUsuario { get; init; }
    public required string Nombre { get; init; }
    public required string Apellido { get; init; }

    /// <summary>Tiene una clave temporal: la UI tiene que pedirle que la cambie antes de seguir.</summary>
    public required bool DebeCambiarClave { get; init; }

    public required IReadOnlyList<string> Permisos { get; init; }
}
