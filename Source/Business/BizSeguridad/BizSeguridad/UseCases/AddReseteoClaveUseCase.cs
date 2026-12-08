using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Un administrador le resetea la clave a un usuario: la API genera una temporal, la devuelve una sola vez y el usuario
/// la tiene que cambiar al entrar (DebeCambiarClave). Además lo desbloquea y le cierra todas las sesiones.
/// <c>detalle</c> va a la bitácora: el comando de consola deja ahí quién lo corrió.
/// </summary>
public class AddReseteoClaveUseCase(
    IUnitOfWork unitOfWork,
    IUsuarioRepository usuarioRepository,
    IEventoSeguridadRepository eventoRepository,
    IHasherClaves hasher,
    IBloqueoSeguridad bloqueo)
{
    public async Task<Result<ClaveTemporal>> ExecuteAsync(int usuarioId, int actorUserId, string? ip, string? detalle, CancellationToken ct)
    {
        var usuario = await usuarioRepository.GetDetalleAsync(usuarioId, ct);
        if (!usuario.IsSuccess)
            return usuario.ToFailure<ClaveTemporal>();

        if (usuario.Value!.EsSistema)
            return Result<ClaveTemporal>.Failure(Errors.Seguridad.UsuarioSistema);

        // El hash se calcula antes de abrir la transacción: es lento a propósito.
        var clave = GeneradorClaveTemporal.Generar();
        var hash = hasher.Hashear(clave);

        var reseteo = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await bloqueo.BloquearAsync(token);
            if (!await usuarioRepository.GuardarClaveAsync(new GuardadoClaveCommand(usuarioId, hash, true, actorUserId), token))
                return Result.Failure(Errors.Seguridad.UsuarioNoEncontrado);

            await usuarioRepository.InvalidarSesionesAsync(usuarioId, null, token);
            await eventoRepository.RegistrarAsync(
                new EventoSeguridad(usuarioId, TiposEventoSeguridad.ReseteoClave, actorUserId, detalle, ip), token);
            return Result.Success();
        }, ct);

        return reseteo.IsSuccess
            ? Result<ClaveTemporal>.Success(new ClaveTemporal(usuarioId, clave))
            : reseteo.ToFailure<ClaveTemporal>();
    }
}
