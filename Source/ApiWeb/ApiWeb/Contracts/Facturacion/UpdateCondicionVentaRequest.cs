namespace ApiWeb.Contracts.Facturacion;

/// <summary>Cambio del descuento de una condición de venta: es lo único que se edita.</summary>
public sealed record UpdateCondicionVentaRequest
{
    /// <summary>El rowVersion que vino en el GET, sin tocar.</summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>Obligatorio. Desde 0 y menor a 100, con hasta 2 decimales: 15 = 15 % menos que el precio de lista.</summary>
    public decimal? DescuentoPorcentaje { get; init; }
}
