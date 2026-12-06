namespace BizSeguridad.Commands;

/// <summary>Estado final de un grupo: datos, si está activo y sus permisos. Lo que no viene se quita.</summary>
public sealed record ModificacionGrupoCommand(
    int UserId,
    int Id,
    byte[] RowVersion,
    string Nombre,
    string? Descripcion,
    bool Activo,
    IReadOnlyList<int> PermisoIds);
