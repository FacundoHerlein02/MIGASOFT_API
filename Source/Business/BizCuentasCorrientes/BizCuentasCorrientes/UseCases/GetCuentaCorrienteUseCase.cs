using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>Detalle de una cuenta corriente para la pantalla de modificación.</summary>
public class GetCuentaCorrienteUseCase(IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public Task<Result<CuentaCorrienteDetalle>> ExecuteAsync(int cuentaId, CancellationToken ct) =>
        cuentaCorrienteRepository.GetDetalleAsync(cuentaId, ct);
}
