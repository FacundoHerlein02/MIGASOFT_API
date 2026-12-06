namespace ApiWeb.Contracts.Seguridad;

/// <summary>Alta de un grupo con sus permisos.</summary>
public sealed record AddGrupoRequest : IDatosGrupoRequest
{
    /// <summary>Usuario que da el alta. Hasta que entre el login lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>Clave estable en mayúsculas (p. ej. CAJEROS). No cambia después del alta.</summary>
    public string Codigo { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string? Descripcion { get; init; }

    public IReadOnlyList<int> PermisoIds { get; init; } = [];
}
