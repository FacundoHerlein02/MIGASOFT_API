namespace BizCatalogos.Commands;

/// <summary>Alta de una localidad en su provincia, que no cambia después.</summary>
public sealed record AltaLocalidadCommand(int UserId, int ProvinciaId, string Nombre);
