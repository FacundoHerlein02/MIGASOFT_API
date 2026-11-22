using BizClientes.Interfaces;
using BizClientes.QueryResults;
using BizCore.Results;

namespace BizClientes.UseCases;

/// <summary>Detalle completo de un cliente para la pantalla de modificación.</summary>
public class GetClienteUseCase(IClienteRepository clienteRepository)
{
    public Task<Result<ClienteDetalle>> ExecuteAsync(int clienteId, CancellationToken ct) =>
        clienteRepository.GetDetalleAsync(clienteId, ct);
}
