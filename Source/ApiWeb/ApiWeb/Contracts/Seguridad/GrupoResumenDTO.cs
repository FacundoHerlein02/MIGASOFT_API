namespace ApiWeb.Contracts.Seguridad;

/// <summary>Renglón de la lista de grupos.</summary>
public sealed record GrupoResumenDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
    public required bool Activo { get; init; }
    public required int CantidadUsuarios { get; init; }
}
