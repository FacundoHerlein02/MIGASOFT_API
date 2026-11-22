namespace BizEnvases.Domain;

/// <summary>Cambio neto de stock a aplicar en un envase de una sucursal.</summary>
public sealed record DeltaStock(int EnvaseId, int SucursalId, int Delta);
