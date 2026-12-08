namespace ApiWeb.Contracts.Seguridad;

/// <summary>Cambio de la propia clave: la actual (o la temporal del reseteo) y la nueva.</summary>
public sealed record UpdateClaveRequest
{
    public string ClaveActual { get; init; } = string.Empty;

    public string ClaveNueva { get; init; } = string.Empty;
}
