namespace BizCatalogos.Commands;

/// <summary>Baja lógica de un punto de venta que ninguna sucursal vigente usa.</summary>
public sealed record BajaPuntoVentaCommand(int UserId, int Id, byte[] RowVersion);
