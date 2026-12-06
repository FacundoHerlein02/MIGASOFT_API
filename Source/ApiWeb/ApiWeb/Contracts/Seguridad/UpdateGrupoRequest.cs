namespace ApiWeb.Contracts.Seguridad;

/// <summary>Estado final de un grupo: los permisos que no vienen se le quitan. El código no cambia.</summary>
public sealed record UpdateGrupoRequest : IDatosGrupoRequest
{
    /// <summary>Usuario que modifica. Hasta que entre el login lo informa la UI.</summary>
    public int UserId { get; init; }

    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Nombre { get; init; } = string.Empty;

    public string? Descripcion { get; init; }

    /// <summary>false = sus permisos dejan de valer para todos sus usuarios. true por defecto.</summary>
    public bool Activo { get; init; } = true;

    public IReadOnlyList<int> PermisoIds { get; init; } = [];
}
