namespace BizFacturacion.Commands;

/// <summary>
/// Venta de contado, con tarjeta o a cuenta corriente. La letra, los precios, el IVA, el número y la fecha los pone la API. ClaveEmision la
/// genera quien emite, una por venta: repetir el pedido devuelve la factura ya emitida. ClienteId null = el consumidor
/// final de la sucursal. CuentaCorriente null = no se financia nada en una cuenta.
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
    VentaCuentaCorriente? CuentaCorriente,
    bool PuedeCambiarPrecio);

/// <summary>Quién compra, en una venta a consumidor final.</summary>
public sealed record DatosReceptor(string Nombre, string Dni);

/// <summary>PrecioUnitario null = el de la lista. Cambiarlo o dar un descuento pide permiso.</summary>
public sealed record LineaVenta(int ArticuloId, decimal Cantidad, decimal? PrecioUnitario, decimal DescuentoPorcentaje);

/// <summary>Importe es la parte de la venta que cubre este pago, sin el interés del plan: lo suma la API.</summary>
public sealed record PagoVenta(
    int TipoMedioPagoId, decimal Importe, int? MarcaTarjetaId, int? PlanFinanciacionId, string? NumeroReferencia);

/// <summary>
/// La parte de la venta que queda debiendo en una cuenta. Importe va sin el interés, igual que en los pagos: las cuotas dicen
/// qué plan propio se usa y cuánto agrega.
/// </summary>
public sealed record VentaCuentaCorriente(int CuentaCorrienteId, decimal Importe, short CantidadCuotas);
