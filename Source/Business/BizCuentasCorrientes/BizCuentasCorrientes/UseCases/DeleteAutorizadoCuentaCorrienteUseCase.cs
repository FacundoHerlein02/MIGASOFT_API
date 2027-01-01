using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Desvincula (baja lógica) a un autorizado de la cuenta. No se permite mientras tenga deuda propia en la cuenta:
/// primero se cancela (la paga él o el titular). La deuda del titular o de otros autorizados no lo frena. Se mira con la
/// cuenta bloqueada, para que no entre una compra suya en el medio.
/// </summary>
public class DeleteAutorizadoCuentaCorrienteUseCase(
    IUnitOfWork unitOfWork,
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository,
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

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await cuentaCorrienteRepository.BloquearAsync(comando.CuentaId, token);

            return await referencias.TieneDeudaPendienteDeClienteAsync(comando.CuentaId, actual.Value!.ClienteId, token)
                ? Result.Failure(Errors.CuentasCorrientes.AutorizadoConDeuda)
                : await autorizadoRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, token);
        }, ct);
    }
}
