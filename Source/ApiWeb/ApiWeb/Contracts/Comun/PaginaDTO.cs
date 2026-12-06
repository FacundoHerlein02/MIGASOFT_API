namespace ApiWeb.Contracts.Comun;

/// <summary>Una página de resultados. Total es la cantidad de filas de toda la consulta, para armar el paginador.</summary>
public sealed record PaginaDTO<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int Pagina { get; init; }
    public required int Tamanio { get; init; }
    public required int Total { get; init; }
}
