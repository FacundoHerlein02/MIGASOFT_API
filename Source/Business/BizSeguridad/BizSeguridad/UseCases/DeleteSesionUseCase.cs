using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Logout: revoca la sesión del token y nada más (las otras sesiones del usuario siguen abiertas). Como cada request
/// valida la sesión contra la base, el token de acceso deja de servir en ese momento.
/// </summary>
public class DeleteSesionUseCase(
    IUnitOfWork unitOfWork,
    ISesionRepository sesionRepository,
    IEventoSeguridadRepository eventoRepository)
{
    // El actor es el propio usuario: ActorUserId queda vacío, igual que en el ingreso.
    public Task<Result> ExecuteAsync(Guid sesionId, int usuarioId, string? ip, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await sesionRepository.RevocarAsync(sesionId, MotivosRevocacion.Logout, token);
            await eventoRepository.RegistrarAsync(new EventoSeguridad(usuarioId, TiposEventoSeguridad.Logout, null, null, ip), token);
            return Result.Success();
        }, ct);
}
