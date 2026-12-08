namespace ApiWeb.Contracts.Seguridad;

/// <summary>La sesión del token que se mandó: hasta cuándo dura y de quién es.</summary>
public sealed record SesionActualDTO
{
    public required DateTime SesionExpiraUtc { get; init; }
    public required UsuarioSesionDTO Usuario { get; init; }
}
