using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Un administrador le cierra todas las sesiones a un usuario (p. ej. le robaron la notebook): SecurityStamp nuevo y
/// sesiones revocadas, así que sus tokens dejan de servir al instante. La clave no cambia.
/// </summary>
public class DeleteSesionesUsuarioUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IBloqueoSeguridad bloqueo)
{
    public async Task<Result> ExecuteAsync(int usuarioId, int actorUserId, string? ip, CancellationToken ct)
    {
        var usuario = await usuarioRepository.GetDetalleAsync(usuarioId, ct);
        if (!usuario.IsSuccess)
            return usuario;

        if (usuario.Value!.EsSistema)
            return Result.Failure(Errors.Seguridad.UsuarioSistema);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await bloqueo.BloquearAsync(token);
            await usuarioRepository.InvalidarSesionesAsync(usuarioId, null, token);
            await eventoRepository.RegistrarAsync(
                new EventoSeguridad(usuarioId, TiposEventoSeguridad.CierreSesiones, actorUserId, null, ip), token);
            return Result.Success();
        }, ct);
    }
}
