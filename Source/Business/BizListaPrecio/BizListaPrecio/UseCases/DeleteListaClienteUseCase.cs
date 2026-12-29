using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;

namespace BizListaPrecio.UseCases;

/// <summary>Le quita una lista a un cliente. Si se queda sin ninguna, paga la predeterminada.</summary>
public class DeleteListaClienteUseCase(IClienteListaPrecioRepository listasCliente)
{
    public async Task<Result> ExecuteAsync(ListaClienteCommand comando, CancellationToken ct) =>
        await listasCliente.ExisteClienteAsync(comando.ClienteId, ct)
            ? await listasCliente.SoftDeleteAsync(comando.UserId, comando.ClienteId, comando.ListaPrecioId, ct)
            : Result.Failure(Errors.Clientes.NoEncontrado);
}
