namespace ApiWeb.Contracts.Facturacion;

/// <summary>Venta de contado o con tarjeta. La letra, el número, la fecha (hoy), los precios y el IVA los pone la API.</summary>
public sealed record AddFacturaRequest
{
    /// <summary>
    /// Un GUID nuevo por venta. Si no llegó la respuesta, se repite el pedido con la misma clave: no se emite dos veces.
    /// </summary>
    public Guid ClaveEmision { get; init; }

    /// <summary>Sucursal que vende: de ahí salen el stock y el punto de venta.</summary>
    public int SucursalId { get; init; }

    /// <summary>Quién compra. Sin él, la venta va al cliente consumidor final de la sucursal.</summary>
    public int? ClienteId { get; init; }

    /// <summary>Solo hace falta si el cliente tiene varias listas de precio.</summary>
    public int? ListaPrecioId { get; init; }

    /// <summary>Contado o Tarjeta (ver GET MIGASOFT/condiciones-venta). Cuenta corriente todavía no.</summary>
    public int CondicionVentaId { get; init; }

    public string? Observaciones { get; init; }

    /// <summary>Quién compra, solo en una venta a consumidor final. Obligatorio desde el importe que fija ARCA.</summary>
    public ReceptorRequest? Receptor { get; init; }

    /// <summary>Hasta 200. Un artículo se puede repetir, por ejemplo con otro precio.</summary>
    public IReadOnlyList<LineaFacturaRequest> Lineas { get; init; } = [];

    /// <summary>Tienen que sumar el total de la venta con IVA, sin el interés de la tarjeta.</summary>
    public IReadOnlyList<PagoFacturaRequest> Pagos { get; init; } = [];
}

/// <summary>Nombre y documento de quien compra sin ser cliente. No crea un cliente.</summary>
public sealed record ReceptorRequest
{
    public string Nombre { get; init; } = string.Empty;

    /// <summary>Solo los números, sin puntos.</summary>
    public string Dni { get; init; } = string.Empty;
}

/// <summary>Un artículo vendido.</summary>
public sealed record LineaFacturaRequest
{
    public int ArticuloId { get; init; }

    /// <summary>En la unidad base del artículo.</summary>
    public decimal Cantidad { get; init; }

    /// <summary>Sin IVA. Sin él se usa el de la lista. Uno distinto pide el permiso COMPROBANTES_CAMBIAR_PRECIO.</summary>
    public decimal? PrecioUnitario { get; init; }

    /// <summary>Descuento del renglón: 10 = 10 % menos. Pide el permiso COMPROBANTES_CAMBIAR_PRECIO.</summary>
    public decimal DescuentoPorcentaje { get; init; }
}

/// <summary>Con qué se paga una parte de la venta.</summary>
public sealed record PagoFacturaRequest
{
    /// <summary>Un medio de GET MIGASOFT/medios-pago. Cheque todavía no.</summary>
    public int TipoMedioPagoId { get; init; }

    /// <summary>La parte de la venta que cubre, con IVA y sin el interés del plan: lo agrega la API.</summary>
    public decimal Importe { get; init; }

    /// <summary>Obligatoria con tarjeta.</summary>
    public int? MarcaTarjetaId { get; init; }

    /// <summary>Un plan de esa marca, solo con tarjeta de crédito. Sin él, es en un pago.</summary>
    public int? PlanFinanciacionId { get; init; }

    /// <summary>Número de cupón o de transferencia. Obligatorio si el medio lo requiere.</summary>
    public string? NumeroReferencia { get; init; }
}
