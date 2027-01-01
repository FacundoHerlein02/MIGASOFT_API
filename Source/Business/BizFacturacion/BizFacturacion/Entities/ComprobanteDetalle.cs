namespace BizFacturacion.Entities;

/// <summary>Renglón de un comprobante, con sus datos congelados al emitir. No se modifica después.</summary>
public class ComprobanteDetalle
{
    public int Id { get; init; }

    public int ComprobanteId { get; init; }

    public short Orden { get; init; }

    /// <summary>Qué es el renglón (TiposRenglon): un artículo siempre lleva ArticuloId y los demás nunca.</summary>
    public required string TipoRenglon { get; init; }

    /// <summary>Null = renglón de concepto (un interés, un ajuste de precio): no lleva unidad ni mueve stock.</summary>
    public int? ArticuloId { get; init; }

    /// <summary>Unidad del artículo al emitir. Null solo en un renglón de concepto.</summary>
    public string? UnidadSimbolo { get; init; }

    /// <summary>En una devolución, el renglón de la factura que se devuelve.</summary>
    public int? DetalleOrigenId { get; init; }

    public required string Descripcion { get; init; }

    public decimal Cantidad { get; init; }

    public decimal PrecioUnitario { get; init; }

    public decimal Descuento { get; init; }

    /// <summary>Congelado del artículo: gravado, exento o no gravado (TratamientosIVA).</summary>
    public required string TratamientoIVA { get; init; }

    public int AlicuotaIVAId { get; init; }

    public decimal AlicuotaIVA { get; init; }

    public decimal Neto { get; init; }

    public decimal IVA { get; init; }

    public int CreateUserId { get; init; }

    public DateTime CreatedDateUtc { get; init; }
}
