using BizCore.Interfaces;
using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Interfaces;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Baja lógica de una cuenta corriente y de sus autorizados, en una transacción.
/// No se permite si la cuenta tiene deuda pendiente: se mira con la cuenta bloqueada, para que no entre una venta en el medio.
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

        // Cuenta y autorizados se dan de baja juntos o no se da de baja nada.
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await cuentaCorrienteRepository.BloquearAsync(comando.Id, token);

            return await referencias.TieneDeudaPendienteAsync(comando.Id, token)
                ? Result.Failure(Errors.CuentasCorrientes.TieneDeuda)
                : await cuentaCorrienteRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, token);
        }, ct);
    }
}
