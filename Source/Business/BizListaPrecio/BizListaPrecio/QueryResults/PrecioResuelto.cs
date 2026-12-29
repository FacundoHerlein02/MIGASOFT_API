namespace BizListaPrecio.QueryResults;

/// <summary>El precio sin IVA que paga el cliente y la lista de la que salió.</summary>
public sealed record PrecioResuelto(int ArticuloId, decimal Precio, int ListaPrecioId, bool EsPredeterminada);
