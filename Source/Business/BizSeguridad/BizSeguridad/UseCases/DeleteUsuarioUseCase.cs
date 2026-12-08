using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Baja lógica de un usuario: invalida sus sesiones y queda en la bitácora. Nadie se da de baja a sí mismo,
/// SISTEMA no se toca y la baja no puede dejar al sistema sin administradores.
/// </summary>
public class DeleteUsuarioUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IBloqueoSeguridad bloqueo,
    GuardiaAdministradores guardia)
{
    public async Task<Result> ExecuteAsync(BajaUsuarioCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        var actual = await usuarioRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        if (actual.Value!.EsSistema)
            return Result.Failure(Errors.Seguridad.UsuarioSistema);

        if (comando.Id == comando.UserId)
            return Result.Failure(Errors.Seguridad.AutoBaja);

        return await unitOfWork.ExecuteInTransactionAsync<Result>(async token =>
        {
            await bloqueo.BloquearAsync(token);
            var habiaAdministrador = await guardia.HayAdministradorAsync(token);

            var baja = await usuarioRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, token);
            if (!baja.IsSuccess)
                return baja;

            await usuarioRepository.InvalidarSesionesAsync(comando.Id, null, token);
            await eventoRepository.RegistrarAsync(new EventoSeguridad(comando.Id, TiposEventoSeguridad.Baja, comando.UserId), token);

            return await guardia.VerificarAsync(habiaAdministrador, token);
        }, ct);
    }
}
