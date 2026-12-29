using BizCore.Results;
using BizListaPrecio.Entities;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Las listas que tiene un cliente: las que puede elegir al comprar o, si se pide, también las inactivas.</summary>
public class GetListasClienteUseCase(IClienteListaPrecioRepository listasCliente)
{
    public async Task<Result<IReadOnlyList<ListaPrecio>>> ExecuteAsync(int clienteId, bool incluirInactivas, CancellationToken ct) =>
        await listasCliente.ExisteClienteAsync(clienteId, ct)
            ? Result<IReadOnlyList<ListaPrecio>>.Success(await listasCliente.GetListasAsync(clienteId, incluirInactivas, ct))
            : Result<IReadOnlyList<ListaPrecio>>.Failure(Errors.Clientes.NoEncontrado);
}
