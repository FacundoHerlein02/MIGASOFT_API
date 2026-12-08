namespace BizSeguridad.Commands;

/// <summary>
/// El usuario de la sesión cambia su propia clave. UsuarioId, SesionId y NombreUsuario salen del token, nunca del request.
/// </summary>
public sealed record CambioClaveCommand(
    int UsuarioId, Guid SesionId, string NombreUsuario, string ClaveActual, string ClaveNueva, string? Ip);
