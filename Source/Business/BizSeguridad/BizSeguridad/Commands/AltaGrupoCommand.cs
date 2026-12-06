namespace BizSeguridad.Commands;

/// <summary>Alta de un grupo con sus permisos. El código no cambia después: los scripts lo referencian.</summary>
public sealed record AltaGrupoCommand(
    int UserId,
    string Codigo,
    string Nombre,
    string? Descripcion,
    IReadOnlyList<int> PermisoIds);
