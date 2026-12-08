namespace ApiWeb.Contracts.Seguridad;

/// <summary>
/// Una opción del menú que el usuario puede ver. <see cref="Codigo"/> es la clave estable que la UI traduce a una pantalla
/// registrada en su código; una carpeta trae sus hijas visibles, ya ordenadas.
/// </summary>
public sealed record OpcionMenuDTO
{
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public string? Tooltip { get; init; }
    /// <summary>Clave del icono, que resuelve la UI.</summary>
    public string? Icono { get; init; }
    public required IReadOnlyList<OpcionMenuDTO> Hijas { get; init; }
}
