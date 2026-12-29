namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Estado final de una lista de precios. La moneda no cambia y los precios se modifican aparte.</summary>
public sealed record UpdateListaPrecioRequest : IDatosListaPrecioRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    public string Codigo { get; init; } = string.Empty;

    public string Descripcion { get; init; } = string.Empty;

    /// <summary>Obligatorio. false = los clientes que la tienen dejan de usarla.</summary>
    public bool? Activo { get; init; }

    /// <summary>Obligatorio. true = pasa a ser la general de su moneda, en lugar de la que lo era.</summary>
    public bool? EsPredeterminada { get; init; }
}
