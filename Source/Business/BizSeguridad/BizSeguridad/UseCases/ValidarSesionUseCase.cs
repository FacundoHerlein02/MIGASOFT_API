using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>
/// Se ejecuta en cada request con token: la firma ya la validó la API, esto confirma contra la base que la sesión
/// sigue abierta, que es de ese usuario y que su SecurityStamp no cambió (clave, baja o cierre de sesiones).
/// </summary>
public class ValidarSesionUseCase(ISesionRepository sesionRepository)
{
    public async Task<SesionVigente?> ExecuteAsync(Guid sesionId, int usuarioId, Guid securityStamp, CancellationToken ct)
    {
        var sesion = await sesionRepository.GetVigenteAsync(sesionId, ct);
        return sesion is not null && sesion.UsuarioId == usuarioId && sesion.SecurityStamp == securityStamp ? sesion : null;
    }
}
