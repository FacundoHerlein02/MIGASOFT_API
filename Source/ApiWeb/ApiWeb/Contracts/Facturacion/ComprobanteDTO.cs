namespace ApiWeb.Contracts.Facturacion;

/// <summary>Un comprobante completo: qué se vendió, con qué se pagó y qué impuestos se cobraron.</summary>
public sealed record ComprobanteDTO
{
    public required int Id { get; init; }

    /// <summary>Código estable del tipo: FACTA, FACTB...</summary>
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
    public required ReceptorDTO? Receptor { get; init; }
    public required int? CondicionVentaId { get; init; }
    public required string? CondicionVenta { get; init; }

    /// <summary>Código ISO de la moneda.</summary>
    public required string Moneda { get; init; }

    public required decimal Cotizacion { get; init; }
    public required string? Observaciones { get; init; }

    /// <summary>En una nota de crédito, la factura que corrige.</summary>
    public required int? DocumentoOrigenId { get; init; }

    public required IReadOnlyList<RenglonComprobanteDTO> Renglones { get; init; }
    public required IReadOnlyList<PagoComprobanteDTO> Pagos { get; init; }

    /// <summary>Lo que quedó debiendo. null si no se vendió a cuenta corriente.</summary>
    public required CuentaCorrienteComprobanteDTO? CuentaCorriente { get; init; }

    /// <summary>Suma de los renglones sin IVA, antes de los descuentos.</summary>
    public required decimal SubTotal { get; init; }

    public required decimal Descuento { get; init; }
    public required decimal NetoGravado { get; init; }
    public required decimal NoGravado { get; init; }
    public required decimal Exento { get; init; }
    public required IvaComprobanteDTO Iva { get; init; }

    /// <summary>Todos los tributos menos el IVA.</summary>
    public required TributosComprobanteDTO Tributos { get; init; }

    public required decimal Total { get; init; }
}

/// <summary>A nombre de quién salió. DocTipo es el código de ARCA: 80 CUIT, 96 DNI, 99 sin identificar.</summary>
public sealed record ReceptorDTO
{
    public required short DocTipo { get; init; }
    public required string? DocNro { get; init; }
    public required string? Nombre { get; init; }

    /// <summary>Categoría de IVA que tenía al emitirse. No cambia aunque después cambie la del cliente.</summary>
    public required string? CategoriaIVA { get; init; }
}

/// <summary>La venta a cuenta corriente: qué cuenta responde y cuándo vence cada cuota.</summary>
public sealed record CuentaCorrienteComprobanteDTO
{
    public required int CuentaCorrienteId { get; init; }

    /// <summary>Puede no ser quien compró: un autorizado compra con la cuenta de otro.</summary>
    public required string? Titular { get; init; }

    public required string? Plan { get; init; }

    /// <summary>Suma de las cuotas, con el interés incluido.</summary>
    public required decimal Total { get; init; }

    public required IReadOnlyList<CuotaComprobanteDTO> Cuotas { get; init; }
}

public sealed record CuotaComprobanteDTO
{
    public required short Numero { get; init; }
    public required DateOnly FechaVencimiento { get; init; }
    public required decimal Importe { get; init; }
}

/// <summary>Un renglón. Sin artículo es un concepto, por ejemplo un interés.</summary>
public sealed record RenglonComprobanteDTO
{
    public required short Orden { get; init; }

    /// <summary>A artículo, I interés, C otro concepto.</summary>
    public required string Tipo { get; init; }

    public required int? ArticuloId { get; init; }
    public required string? ArticuloCodigo { get; init; }
    public required string Descripcion { get; init; }
    public required string? Unidad { get; init; }
    public required decimal Cantidad { get; init; }

    /// <summary>Sin IVA.</summary>
    public required decimal PrecioUnitario { get; init; }

    /// <summary>En pesos, no en porcentaje.</summary>
    public required decimal Descuento { get; init; }

    /// <summary>G gravado, E exento, N no gravado.</summary>
    public required string TratamientoIVA { get; init; }

    public required decimal AlicuotaIVA { get; init; }
    public required decimal Neto { get; init; }
    public required decimal Iva { get; init; }
}

/// <summary>Un pago, con el interés del plan incluido.</summary>
public sealed record PagoComprobanteDTO
{
    public required int TipoMedioPagoId { get; init; }
    public required string MedioPago { get; init; }
    public required decimal Importe { get; init; }
    public required string? MarcaTarjeta { get; init; }
    public required string? Plan { get; init; }
    public required short? CantidadCuotas { get; init; }
    public required string? NumeroReferencia { get; init; }
}

/// <summary>El IVA del comprobante, por alícuota.</summary>
public sealed record IvaComprobanteDTO
{
    public required decimal Total { get; init; }
    public required IReadOnlyList<IvaAlicuotaDTO> Detalle { get; init; }
}

public sealed record IvaAlicuotaDTO
{
    public required decimal Alicuota { get; init; }
    public required decimal Base { get; init; }
    public required decimal Importe { get; init; }
}

/// <summary>Los demás tributos, agrupados por tipo. Vacío si no se cobró ninguno.</summary>
public sealed record TributosComprobanteDTO
{
    public required decimal Total { get; init; }
    public required IReadOnlyList<TributoTipoDTO> Detalle { get; init; }
}

public sealed record TributoTipoDTO
{
    public required string Tipo { get; init; }
    public required decimal Total { get; init; }
    public required IReadOnlyList<TributoJurisdiccionDTO> Jurisdicciones { get; init; }
}

/// <summary>Provincia null = tributo nacional.</summary>
public sealed record TributoJurisdiccionDTO
{
    public required string? Provincia { get; init; }
    public required decimal Base { get; init; }
    public required decimal Alicuota { get; init; }
    public required decimal Importe { get; init; }
}
