namespace BizSeguridad.QueryResults;

/// <summary>Una opción que el usuario puede ver, con sus hijas visibles ya ordenadas.</summary>
public sealed record OpcionMenu(
    string Codigo,
    string Descripcion,
    string? Tooltip,
    string? Icono,
    IReadOnlyList<OpcionMenu> Hijas);
