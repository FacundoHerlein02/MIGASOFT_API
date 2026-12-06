namespace BizSeguridad.QueryResults;

/// <summary>
/// Un permiso del catálogo visto desde un usuario: qué grupos activos suyos lo otorgan y si tiene una excepción
/// (true permitido, false denegado, null ninguna). El efectivo lo calcula ReglasPermisos.
/// </summary>
public sealed record PermisoUsuario(
    int PermisoId,
    string Codigo,
    string Descripcion,
    string Modulo,
    IReadOnlyList<string> Grupos,
    bool? Excepcion);
