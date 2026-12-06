namespace ApiWeb.Contracts.Articulos;

/// <summary>Fila de la búsqueda de artículos.</summary>
public sealed record ArticuloResumenDTO
{
    public required int Id { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string ArticuloTipoId { get; init; }
    public required string UnidadMedidaSimbolo { get; init; }
    public required bool ControlaStock { get; init; }
    public required bool Activo { get; init; }
}
