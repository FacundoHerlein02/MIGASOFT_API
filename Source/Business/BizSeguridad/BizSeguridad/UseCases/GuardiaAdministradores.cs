using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Regla del último administrador: un cambio no puede dejar sin administradores a un sistema que tenía alguno.
/// Se usa dentro de la transacción y con el bloqueo de seguridad tomado: se mira antes de escribir y después de
/// escribir, y ninguna otra escritura de seguridad corre en el medio. Si el cambio los deja en cero, el caso de uso
/// devuelve el fallo y la transacción se deshace.
/// </summary>
public class GuardiaAdministradores(IUsuarioRepository usuarioRepository)
{
    /// <summary>Hay al menos un usuario activo con USUARIOS_ADMINISTRAR efectivo.</summary>
    public async Task<bool> HayAdministradorAsync(CancellationToken ct) =>
        ReglasPermisos.AlguienLoTiene(await usuarioRepository.GetAccesosAsync(CodigosPermiso.UsuariosAdministrar, ct));

    /// <summary>Después de escribir: si antes había administrador y ahora no queda ninguno, es un fallo.</summary>
    public async Task<Result> VerificarAsync(bool habiaAdministrador, CancellationToken ct) =>
        habiaAdministrador && !await HayAdministradorAsync(ct)
            ? Result.Failure(Errors.Seguridad.UltimoAdministrador)
            : Result.Success();
}
