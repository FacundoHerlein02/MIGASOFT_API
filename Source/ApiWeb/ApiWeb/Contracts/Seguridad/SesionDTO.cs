namespace ApiWeb.Contracts.Seguridad;

/// <summary>Respuesta del login. El refresh token sale solo acá: guardalo en el cliente, la API no lo puede volver a dar.</summary>
public sealed record SesionDTO
{
    /// <summary>Va en cada request como "Authorization: Bearer ...".</summary>
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiraUtc { get; init; }

    /// <summary>Sirve para pedir un token de acceso nuevo sin volver a pedir la clave.</summary>
    public required string RefreshToken { get; init; }

    /// <summary>Tope de la sesión: después hay que volver a iniciar sesión.</summary>
    public required DateTime SesionExpiraUtc { get; init; }

    public required UsuarioSesionDTO Usuario { get; init; }
}
