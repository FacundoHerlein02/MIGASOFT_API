using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Modificación de límite, observaciones y activo de una cuenta, protegida por su RowVersion.
/// Titular y moneda no se pueden cambiar. Devuelve el estado nuevo.
/// </summary>
public class UpdateCuentaCorrienteUseCase(IClienteCuentaCorrienteRepository cuentaCorrienteRepository)
{
    public async Task<Result<CuentaCorrienteDetalle>> ExecuteAsync(
        ModificacionCuentaCorrienteCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<CuentaCorrienteDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result<CuentaCorrienteDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var actual = await cuentaCorrienteRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var modificacion = await cuentaCorrienteRepository.UpdateAsync(comando.UserId,
        [
            new ClienteCuentaCorriente
            {
                Id = comando.Id,
                LimiteCredito = comando.LimiteCredito,
                Observaciones = comando.Observaciones,
                Activo = comando.Activo,
                RowVersion = comando.RowVersion
            }
        ], ct);

        // La UI necesita el RowVersion nuevo para seguir editando.
        return modificacion.IsSuccess
            ? await cuentaCorrienteRepository.GetDetalleAsync(comando.Id, ct)
            : modificacion.ToFailure<CuentaCorrienteDetalle>();
    }
}
