using BizCore.Results;
using BizCuentasCorrientes.Commands;
using BizCuentasCorrientes.Entities;
using BizCuentasCorrientes.Interfaces;
using BizCuentasCorrientes.QueryResults;

namespace BizCuentasCorrientes.UseCases;

/// <summary>
/// Modificación de observaciones y activo de un autorizado, protegida por su RowVersion. Suspenderlo (Activo = false)
/// se permite aunque tenga deuda: es justamente lo que se hace con el que no paga. Devuelve el estado nuevo.
/// </summary>
public class UpdateAutorizadoCuentaCorrienteUseCase(IAutorizadoCuentaCorrienteRepository autorizadoRepository)
{
    public async Task<Result<AutorizadoDetalle>> ExecuteAsync(ModificacionAutorizadoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<AutorizadoDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result<AutorizadoDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe en esa cuenta) de 409 (lo modificó otro usuario).
        var actual = await autorizadoRepository.GetDetalleAsync(comando.CuentaId, comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var modificacion = await autorizadoRepository.UpdateAsync(comando.UserId, new ClienteCuentaCorrienteAutorizado
        {
            Id = comando.Id,
            Observaciones = comando.Observaciones,
            Activo = comando.Activo,
            RowVersion = comando.RowVersion
        }, ct);

        // La UI necesita el RowVersion nuevo para seguir editando.
        return modificacion.IsSuccess
            ? await autorizadoRepository.GetDetalleAsync(comando.CuentaId, comando.Id, ct)
            : modificacion.ToFailure<AutorizadoDetalle>();
    }
}
