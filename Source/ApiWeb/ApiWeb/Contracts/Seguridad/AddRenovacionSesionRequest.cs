namespace ApiWeb.Contracts.Seguridad;

/// <summary>Renovación del token de acceso: lleva el refresh token del login o de la renovación anterior.</summary>
public sealed record AddRenovacionSesionRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}
