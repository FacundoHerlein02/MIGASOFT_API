using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>Cuentas corrientes de un cliente, una por moneda. Sin cuentas = lista vacía.</summary>
public class GetCuentasCorrientesClienteUseCase(IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<IReadOnlyList<CuentaCorrienteDetalle>>> ExecuteAsync(int clienteId, CancellationToken ct) =>
        Result<IReadOnlyList<CuentaCorrienteDetalle>>.Success(
            await cuentaCorrienteRepository.GetByClienteAsync(clienteId, ct));
}
