namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Carga de precios de artículos que todavía no están en la lista. Todo o nada, hasta 200 por pedido.</summary>
public sealed record AddPreciosRequest
{
    public IReadOnlyList<PrecioNuevoRequest> Precios { get; init; } = [];
}

/// <summary>Precio de un artículo nuevo en la lista.</summary>
public sealed record PrecioNuevoRequest
{
    public int ArticuloId { get; init; }

    /// <summary>Obligatorio. Sin IVA, por unidad base del artículo.</summary>
    public decimal? Precio { get; init; }
}

/// <summary>Cambio de precios ya cargados: solo las filas que cambiaron. Todo o nada, hasta 200 por pedido.</summary>
public sealed record UpdatePreciosRequest
{
    public IReadOnlyList<PrecioModificadoRequest> Precios { get; init; } = [];
}

/// <summary>Precio nuevo de una fila que vino en el GET.</summary>
public sealed record PrecioModificadoRequest
{
    public int DetalleId { get; init; }

    /// <summary>Obligatorio. Sin IVA, por unidad base del artículo.</summary>
    public decimal? Precio { get; init; }

    /// <summary>El rowVersion de esa fila en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];
}
