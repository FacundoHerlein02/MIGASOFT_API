namespace BizSeguridad.QueryResults;

/// <summary>
/// Una sesión abierta y no vencida de un usuario activo, con sus permisos efectivos. Se lee en cada request
/// autenticado: así una baja, un cambio de clave o de permisos se aplica al instante.
/// </summary>
public sealed record SesionVigente(
    Guid SesionId,
    int UsuarioId,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    Guid SecurityStamp,
    bool DebeCambiarClave,
    DateTime ExpiraUtc,
    IReadOnlyList<string> Permisos);
