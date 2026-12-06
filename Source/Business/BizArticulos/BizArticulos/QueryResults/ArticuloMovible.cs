namespace BizArticulos.QueryResults;

/// <summary>Lo que hace falta saber de un artículo para mover su stock.</summary>
public sealed record ArticuloMovible(int Id, string Codigo, bool Activo, bool ControlaStock);
