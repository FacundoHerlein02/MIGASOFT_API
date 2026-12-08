namespace ApiWeb.Contracts.Seguridad;

/// <summary>Login con usuario y clave.</summary>
public sealed record AddSesionRequest
{
    public string NombreUsuario { get; init; } = string.Empty;

    public string Clave { get; init; } = string.Empty;

    /// <summary>Aplicación y versión que abre la sesión (p. ej. "MIGASOFT.App 1.4.0"). Queda en la sesión.</summary>
    public string? Cliente { get; init; }
}
