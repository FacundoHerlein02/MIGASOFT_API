namespace BizArticulos.QueryResults;

/// <summary>El artículo que no tenía stock suficiente para una resta. El caso de uso lo traduce a ART_STOCK_INSUFICIENTE.</summary>
public sealed record ArticuloSinStock(int Id, string Codigo, string Descripcion);
