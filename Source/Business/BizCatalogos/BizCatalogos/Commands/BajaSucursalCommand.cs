namespace BizCatalogos.Commands;

/// <summary>Baja lógica de una sucursal sin stock.</summary>
public sealed record BajaSucursalCommand(int UserId, int Id, byte[] RowVersion);
