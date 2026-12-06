namespace BizSeguridad.QueryResults;

/// <summary>Un permiso del catálogo con lo que termina teniendo el usuario y por qué (ver OrigenesPermiso).</summary>
public sealed record PermisoEfectivo(
    int PermisoId,
    string Codigo,
    string Descripcion,
    string Modulo,
    bool Efectivo,
    string? Origen,
    IReadOnlyList<string> Grupos);
