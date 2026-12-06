using BizCore.Results;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Valida lo que se asigna a un usuario o a un grupo: sin repetidos, y que cada grupo y cada permiso exista y esté
/// activo. Acumula todos los errores para que la UI los muestre juntos.
/// </summary>
public class ValidadorAccesos(IGrupoRepository grupoRepository, IPermisoRepository permisoRepository)
{
    public async Task<Result> ValidarUsuarioAsync(
        IReadOnlyList<int> grupoIds, IReadOnlyList<ExcepcionPermiso> excepciones, CancellationToken ct)
    {
        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasPermisos.ValidarAsignaciones(grupoIds, excepciones));

        foreach (var id in await grupoRepository.BuscarInexistentesAsync([.. grupoIds.Distinct()], ct))
            notificacion.Agregar(Errors.Seguridad.ReferenciaInexistente("un grupo", id));
        await AgregarPermisosInexistentesAsync(notificacion, [.. excepciones.Select(e => e.PermisoId)], ct);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    public async Task<Result> ValidarGrupoAsync(IReadOnlyList<int> permisoIds, CancellationToken ct)
    {
        var notificacion = new Notificacion();
        notificacion.Agregar(ReglasPermisos.ValidarPermisos(permisoIds));
        await AgregarPermisosInexistentesAsync(notificacion, permisoIds, ct);

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    private async Task AgregarPermisosInexistentesAsync(Notificacion notificacion, IReadOnlyList<int> permisoIds, CancellationToken ct)
    {
        foreach (var id in await permisoRepository.BuscarInexistentesAsync([.. permisoIds.Distinct()], ct))
            notificacion.Agregar(Errors.Seguridad.ReferenciaInexistente("un permiso", id));
    }
}
