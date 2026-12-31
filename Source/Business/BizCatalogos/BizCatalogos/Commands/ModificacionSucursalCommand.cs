namespace BizCatalogos.Commands;

/// <summary>Estado final de una sucursal. El prefijo solo puede cambiar si todavía no numeró ningún documento.</summary>
public sealed record ModificacionSucursalCommand(
    int UserId, int Id, string Codigo, string Descripcion, string Prefijo, int? PuntoVentaId, int? ClienteConsumidorFinalId, byte[] RowVersion);
