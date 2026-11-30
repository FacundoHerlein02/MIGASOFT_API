using BizCore.Results;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>Detalle de un autorizado de la cuenta, para la pantalla de modificación.</summary>
public class GetAutorizadoCuentaCorrienteUseCase(IAutorizadoCuentaCorrienteRepository autorizadoRepository)
{
    public Task<Result<AutorizadoDetalle>> ExecuteAsync(int cuentaId, int id, CancellationToken ct) =>
        autorizadoRepository.GetDetalleAsync(cuentaId, id, ct);
}
