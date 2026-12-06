namespace ApiWeb.Contracts.Articulos;

/// <summary>Tipo de artículo. Id fijo de una letra: P Producto, M Materia prima, I Insumo, S Servicio.</summary>
public sealed record TipoArticuloDTO
{
    public required string Id { get; init; }
    public required string Descripcion { get; init; }
}
