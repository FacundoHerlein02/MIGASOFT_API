namespace BizFacturacion.QueryResults;

/// <summary>Un comprobante completo, con todo lo que se cobró.</summary>
public sealed record ComprobanteConsultado(
    CabeceraComprobante Cabecera,
    IReadOnlyList<RenglonComprobante> Renglones,
    IReadOnlyList<PagoComprobante> Pagos,
    IReadOnlyList<TributoComprobante> Tributos,
    IReadOnlyList<CuotaComprobante> Cuotas);

/// <summary>Cabecera con sus nombres ya resueltos. PuntoVenta es null en un comprobante con numeración interna.</summary>
public sealed record CabeceraComprobante
{
    public required int Id { get; init; }
    public required string TipoCodigo { get; init; }
    public required string TipoDescripcion { get; init; }
    public required string? Letra { get; init; }
    public required short? PuntoVenta { get; init; }
    public required long Numero { get; init; }
    public required DateOnly Fecha { get; init; }
    public required int SucursalId { get; init; }
    public required string Sucursal { get; init; }
    public required int ClienteId { get; init; }
    public required string Cliente { get; init; }
    public required short? ReceptorDocTipo { get; init; }
    public required string? ReceptorDocNro { get; init; }
    public required string? ReceptorNombre { get; init; }
    public required string? ReceptorCategoriaIVA { get; init; }
    public required int? CondicionVentaId { get; init; }
    public required string? CondicionVenta { get; init; }

    /// <summary>La cuenta que responde por la deuda. null = no se vendió a cuenta corriente.</summary>
    public required int? CuentaCorrienteId { get; init; }

    /// <summary>Titular de la cuenta: puede no ser quien compró.</summary>
    public required string? Titular { get; init; }

    public required string? PlanPropio { get; init; }
    public required string Moneda { get; init; }
    public required decimal Cotizacion { get; init; }
    public required string? Observaciones { get; init; }
    public required int? DocumentoOrigenId { get; init; }
    public required decimal SubTotal { get; init; }
    public required decimal Descuento { get; init; }
    public required decimal NetoGravado { get; init; }
    public required decimal NoGravado { get; init; }
    public required decimal Exento { get; init; }
    public required decimal IVA { get; init; }
    public required decimal OtrosTributos { get; init; }
    public required decimal Total { get; init; }
}

/// <summary>Un renglón. TipoRenglon dice qué es (TiposRenglon): sin artículo es un concepto, por ejemplo un interés.</summary>
public sealed record RenglonComprobante(
    short Orden, string TipoRenglon, int? ArticuloId, string? ArticuloCodigo, string? UnidadSimbolo, string Descripcion, decimal Cantidad,
    decimal PrecioUnitario, decimal Descuento, string TratamientoIVA, decimal AlicuotaIVA, decimal Neto, decimal IVA);

/// <summary>Un pago, con el interés incluido. CantidadCuotas es null si no lleva plan.</summary>
public sealed record PagoComprobante(
    int TipoMedioPagoId, string MedioPago, decimal Importe, string? MarcaTarjeta, string? Plan, short? CantidadCuotas,
    string? NumeroReferencia);

/// <summary>Una cuota de la venta a cuenta corriente, con el interés incluido.</summary>
public sealed record CuotaComprobante(short Numero, DateOnly FechaVencimiento, decimal Importe);

/// <summary>Un tributo del comprobante. Provincia null = nacional.</summary>
public sealed record TributoComprobante(string Tipo, string? Provincia, decimal BaseImponible, decimal Alicuota, decimal Importe);
