namespace BizCatalogos.QueryResults;

/// <summary>Cuáles de los datos únicos de una sucursal ya están tomados por otra.</summary>
public sealed record DatosSucursalEnUso(bool Codigo, bool Descripcion, bool Prefijo);
