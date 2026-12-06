namespace BizSeguridad.QueryResults;

/// <summary>Grupo con sus permisos vigentes y cuántos usuarios vigentes tiene.</summary>
public sealed record GrupoDetalle(
    int Id,
    string Codigo,
    string Nombre,
    string? Descripcion,
    bool Activo,
    IReadOnlyList<PermisoItem> Permisos,
    int CantidadUsuarios,
    byte[] RowVersion);
