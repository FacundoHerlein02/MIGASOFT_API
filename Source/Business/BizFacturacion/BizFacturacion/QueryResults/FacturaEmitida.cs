using BizFacturacion.Domain;

namespace BizFacturacion.QueryResults;

/// <summary>La venta que ya usó una clave de emisión, con lo necesario para saber si un pedido es esa misma venta.</summary>
public sealed record FacturaEmitida(
    int Id, int UserId, int SucursalId, int ClienteId, int? CondicionVentaId, Receptor Receptor,
    IReadOnlyList<LineaEmitida> Lineas, IReadOnlyList<PagoEmitido> Pagos);

/// <summary>Un artículo de la factura, en el orden en que se cargó.</summary>
public sealed record LineaEmitida(int ArticuloId, decimal Cantidad, decimal PrecioUnitario);

/// <summary>Un pago de la factura. Importe incluye el interés; Coeficiente es el del plan (null = sin plan), que nunca cambia.</summary>
public sealed record PagoEmitido(
    int TipoMedioPagoId, int? MarcaTarjetaId, int? PlanFinanciacionId, string? NumeroReferencia, decimal Importe, decimal? Coeficiente);
