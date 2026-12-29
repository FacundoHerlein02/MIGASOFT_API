using BizCore.Results;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Una lista de precio, sin sus precios.</summary>
public class GetListaPrecioUseCase(IListaPrecioRepository listas)
{
    public Task<Result<ListaPrecio>> ExecuteAsync(int id, CancellationToken ct) => listas.GetByIdAsync(id, ct);
}
