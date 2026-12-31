namespace BizFacturacion.Commands;

/// <summary>
/// Venta de contado o con tarjeta. La letra, los precios, el IVA, el número y la fecha los pone la API. ClaveEmision la
/// genera quien emite, una por venta: repetir el pedido devuelve la factura ya emitida. ClienteId null = el consumidor
/// final de la sucursal.
/// </summary>
public sealed record AltaFacturaCommand(
    int UserId,
    Guid ClaveEmision,
    int SucursalId,
    int? ClienteId,
    int? ListaPrecioId,
    int CondicionVentaId,
    string? Observaciones,
    DatosReceptor? Receptor,
    IReadOnlyList<LineaVenta> Lineas,
    IReadOnlyList<PagoVenta> Pagos,
    bool PuedeCambiarPrecio);

/// <summary>Quién compra, en una venta a consumidor final.</summary>
public sealed record DatosReceptor(string Nombre, string Dni);

/// <summary>PrecioUnitario null = el de la lista. Cambiarlo o dar un descuento pide permiso.</summary>
public sealed record LineaVenta(int ArticuloId, decimal Cantidad, decimal? PrecioUnitario, decimal DescuentoPorcentaje);

/// <summary>Importe es la parte de la venta que cubre este pago, sin el interés del plan: lo suma la API.</summary>
public sealed record PagoVenta(
    int TipoMedioPagoId, decimal Importe, int? MarcaTarjetaId, int? PlanFinanciacionId, string? NumeroReferencia);
