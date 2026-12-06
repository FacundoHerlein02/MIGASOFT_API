namespace ApiWeb.Contracts.Articulos;

/// <summary>Unidad de medida de un artículo (p. ej. Kilogramo, KG).</summary>
public sealed record UnidadMedidaDTO
{
    public required int Id { get; init; }
    public required string Descripcion { get; init; }
    public required string Simbolo { get; init; }
}
