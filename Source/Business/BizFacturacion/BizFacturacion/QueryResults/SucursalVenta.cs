namespace BizFacturacion.QueryResults;

/// <summary>Lo que la factura necesita de la sucursal. ClienteConsumidorFinalId null = no vende sin elegir un cliente.</summary>
public sealed record SucursalVenta(int Id, int? ClienteConsumidorFinalId);
