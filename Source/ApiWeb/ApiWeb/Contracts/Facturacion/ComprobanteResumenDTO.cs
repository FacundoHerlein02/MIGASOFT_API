namespace ApiWeb.Contracts.Facturacion;

/// <summary>Un comprobante en una búsqueda: solo los totales. El detalle está en GET MIGASOFT/comprobantes/{id}.</summary>
public sealed record ComprobanteResumenDTO
{
    public required int Id { get; init; }
    public required string TipoCodigo { get; init; }
    public required string? Letra { get; init; }
    public required short? PuntoVenta { get; init; }
    public required long Numero { get; init; }
    public required DateOnly Fecha { get; init; }
    public required int ClienteId { get; init; }
    public required string Cliente { get; init; }

    /// <summary>A nombre de quién salió: en una venta a consumidor final puede no ser el cliente.</summary>
    public required string? ReceptorNombre { get; init; }

    public required string? CondicionVenta { get; init; }
    public required decimal Iva { get; init; }
    public required decimal OtrosTributos { get; init; }
    public required decimal Total { get; init; }
}
