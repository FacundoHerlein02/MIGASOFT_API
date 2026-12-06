namespace BizCore.Paginacion;

/// <summary>Una página de resultados. Total es la cantidad de filas de toda la consulta, para que la UI arme el paginador.</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int NumeroPagina, int TamanioPagina, int Total);
