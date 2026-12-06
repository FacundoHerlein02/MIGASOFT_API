using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Todo el catálogo de permisos visto desde un usuario: si lo termina teniendo y por qué.</summary>
public class GetPermisosUsuarioUseCase(IUsuarioRepository usuarioRepository)
{
    public async Task<Result<IReadOnlyList<PermisoEfectivo>>> ExecuteAsync(int id, CancellationToken ct)
    {
        var usuario = await usuarioRepository.GetDetalleAsync(id, ct);
        if (!usuario.IsSuccess)
            return usuario.ToFailure<IReadOnlyList<PermisoEfectivo>>();

        var permisos = await usuarioRepository.GetPermisosAsync(id, ct);
        return Result<IReadOnlyList<PermisoEfectivo>>.Success([.. permisos.Select(p => new PermisoEfectivo(
            p.PermisoId, p.Codigo, p.Descripcion, p.Modulo,
            ReglasPermisos.EsEfectivo(p.Grupos.Count > 0, p.Excepcion),
            ReglasPermisos.Origen(p.Grupos.Count > 0, p.Excepcion),
            p.Grupos))]);
    }
}
