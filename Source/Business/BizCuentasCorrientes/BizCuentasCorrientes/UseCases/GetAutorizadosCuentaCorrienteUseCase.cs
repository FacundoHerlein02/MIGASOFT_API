using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Autorizados vigentes de una cuenta, con la deuda de cada uno. Cuenta inexistente = 404; cuenta sin autorizados
/// = lista vacía.
/// </summary>
public class GetAutorizadosCuentaCorrienteUseCase(
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository,
    IAutorizadoCuentaCorrienteRepository autorizadoRepository)
{
    public async Task<Result<IReadOnlyList<AutorizadoDetalle>>> ExecuteAsync(int cuentaId, CancellationToken ct)
    {
        var cuenta = await cuentaCorrienteRepository.GetDetalleAsync(cuentaId, ct);
        if (!cuenta.IsSuccess)
            return cuenta.ToFailure<IReadOnlyList<AutorizadoDetalle>>();

        return Result<IReadOnlyList<AutorizadoDetalle>>.Success(await autorizadoRepository.GetByCuentaAsync(cuentaId, ct));
    }
}
