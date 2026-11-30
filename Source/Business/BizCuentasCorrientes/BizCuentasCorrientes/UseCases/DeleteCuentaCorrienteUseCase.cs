using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Baja lógica de una cuenta corriente y de sus autorizados, en una transacción.
/// No se permite si la cuenta tiene deuda pendiente.
/// </summary>
public class DeleteCuentaCorrienteUseCase(
    IUnitOfWork unitOfWork,
    IClienteCuentaCorrienteRepository cuentaCorrienteRepository,
    IReferenciasCuentaCorriente referencias)
{
    public async Task<Result> ExecuteAsync(BajaCuentaCorrienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var actual = await cuentaCorrienteRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        if (await referencias.TieneDeudaPendienteAsync(comando.Id, ct))
            return Result.Failure(Errors.CuentasCorrientes.TieneDeuda);

        // Cuenta y autorizados se dan de baja juntos o no se da de baja nada.
        return await unitOfWork.ExecuteInTransactionAsync(token =>
            cuentaCorrienteRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, token), ct);
    }
}
