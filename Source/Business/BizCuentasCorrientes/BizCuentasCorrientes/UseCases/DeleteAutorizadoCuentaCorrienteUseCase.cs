using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Desvincula (baja lógica) a un autorizado de la cuenta. No se permite mientras tenga deuda propia en la cuenta:
/// primero se cancela (la paga él o el titular). La deuda del titular o de otros autorizados no lo frena.
/// </summary>
public class DeleteAutorizadoCuentaCorrienteUseCase(
    IAutorizadoCuentaCorrienteRepository autorizadoRepository,
    IReferenciasCuentaCorriente referencias)
{
    public async Task<Result> ExecuteAsync(BajaAutorizadoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe en esa cuenta) de 409 (lo modificó otro usuario).
        var actual = await autorizadoRepository.GetDetalleAsync(comando.CuentaId, comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        if (await referencias.TieneDeudaPendienteDeClienteAsync(comando.CuentaId, actual.Value!.ClienteId, ct))
            return Result.Failure(Errors.CuentasCorrientes.AutorizadoConDeuda);

        // Una sola fila: no hace falta transacción.
        return await autorizadoRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, ct);
    }
}
