using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Modificación de un grupo con el estado final de sus datos y permisos, protegida por su RowVersion. Desactivarlo
/// o quitarle permisos cambia los accesos de todos sus usuarios: no puede dejar al sistema sin administradores.
/// </summary>
public class UpdateGrupoUseCase(
    IUnitOfWork unitOfWork,
    IGrupoRepository grupoRepository,
    IBloqueoSeguridad bloqueo,
    ValidadorAccesos validador,
    GuardiaAdministradores guardia)
{
    public async Task<Result<GrupoDetalle>> ExecuteAsync(ModificacionGrupoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<GrupoDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result<GrupoDetalle>.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe) de 409 (lo modificó otro usuario).
        var actual = await grupoRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var validacion = await validador.ValidarGrupoAsync(comando.PermisoIds, ct);
        if (!validacion.IsSuccess)
            return validacion.ToFailure<GrupoDetalle>();

        var modificacion = await unitOfWork.ExecuteInTransactionAsync<Result>(async token =>
        {
            await bloqueo.BloquearAsync(token);
            var habiaAdministrador = await guardia.HayAdministradorAsync(token);

            var escritura = await grupoRepository.UpdateAsync(comando, token);
            return escritura.IsSuccess ? await guardia.VerificarAsync(habiaAdministrador, token) : escritura;
        }, ct);

        return modificacion.IsSuccess
            ? await grupoRepository.GetDetalleAsync(comando.Id, ct)
            : modificacion.ToFailure<GrupoDetalle>();
    }
}
