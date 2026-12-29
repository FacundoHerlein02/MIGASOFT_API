namespace BizListaPrecio.QueryResults;

/// <summary>Precio de un artículo en una lista, con lo necesario para mostrarlo y editarlo.</summary>
public sealed record PrecioLista(
    int DetalleId, int ArticuloId, string Codigo, string Descripcion, string UnidadMedidaSimbolo, decimal Precio, byte[] RowVersion);
