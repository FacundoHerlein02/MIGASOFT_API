namespace BizArticulos.QueryResults;

/// <summary>Un tipo de comprobante que mueve stock, con su grupo (el origen) y si suma o resta.</summary>
public sealed record TipoMovimientoStock(int Id, string Codigo, string Descripcion, string? ImpactoStock, string GrupoCodigo);
