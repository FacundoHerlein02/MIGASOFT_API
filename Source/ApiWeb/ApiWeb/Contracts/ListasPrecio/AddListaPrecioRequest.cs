namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Alta de una lista de precios. Nace activa y sin precios.</summary>
public sealed record AddListaPrecioRequest : IDatosListaPrecioRequest
{
    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Moneda de todos los precios de la lista. No cambia después del alta.</summary>
    public int MonedaId { get; init; }

    /// <summary>true = pasa a ser la general de su moneda, en lugar de la que lo era.</summary>
    public bool EsPredeterminada { get; init; }
}
