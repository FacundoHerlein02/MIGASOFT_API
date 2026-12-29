namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Precio de un artículo en una lista. Para modificarlo se devuelven detalleId y rowVersion sin tocar.</summary>
public sealed record PrecioListaDTO
{
    public required int DetalleId { get; init; }
    public required int ArticuloId { get; init; }
    public required string Codigo { get; init; }
    public required string Descripcion { get; init; }
    public required string UnidadMedidaSimbolo { get; init; }

    /// <summary>Sin IVA, por unidad base del artículo.</summary>
    public required decimal Precio { get; init; }

    public required byte[] RowVersion { get; init; }
}
