namespace BizCatalogos.Commands;

/// <summary>Baja lógica de una localidad que ningún cliente vigente usa.</summary>
public sealed record BajaLocalidadCommand(int UserId, int Id, byte[] RowVersion);
