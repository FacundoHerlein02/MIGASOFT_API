namespace BizSeguridad.QueryResults;

/// <summary>
/// Una opción del menú vigente y activa, tal como está cargada, sin filtrar por permisos. <see cref="Permiso"/> es el
/// código del permiso que pide para verse; null = carpeta.
/// </summary>
public sealed record OpcionCatalogo(
    int Id,
    int? PadreId,
    string Codigo,
    string Descripcion,
    string? Tooltip,
    string? Icono,
    int Orden,
    string? Permiso);
