using BizCore.Results;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Listas de precio, sin sus precios. Son pocas: no se paginan.</summary>
public class GetListasPrecioUseCase(IListaPrecioRepository listas)
{
    public async Task<Result<IReadOnlyList<ListaPrecio>>> ExecuteAsync(bool incluirInactivas, CancellationToken ct) =>
        Result<IReadOnlyList<ListaPrecio>>.Success(await listas.GetAllAsync(incluirInactivas, ct));
}
