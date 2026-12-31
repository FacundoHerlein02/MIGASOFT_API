namespace BizCatalogos.Commands;

/// <summary>Alta de una sucursal. Prefijo es el de su numeración interna: único para siempre.</summary>
public sealed record AltaSucursalCommand(
    int UserId, string Codigo, string Descripcion, string Prefijo, int? PuntoVentaId, int? ClienteConsumidorFinalId);
