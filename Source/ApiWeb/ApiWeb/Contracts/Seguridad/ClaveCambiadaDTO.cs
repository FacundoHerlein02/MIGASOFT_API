namespace ApiWeb.Contracts.Seguridad;

/// <summary>
/// Respuesta del cambio de clave. El token anterior ya no vale: desde ahora va este. El refresh token de la sesión
/// sigue siendo el mismo.
/// </summary>
public sealed record ClaveCambiadaDTO
{
    /// <summary>Va en cada request como "Authorization: Bearer ...".</summary>
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiraUtc { get; init; }

    /// <summary>Tope de la sesión: cambiar la clave no lo estira.</summary>
    public required DateTime SesionExpiraUtc { get; init; }

    public required UsuarioSesionDTO Usuario { get; init; }
}
