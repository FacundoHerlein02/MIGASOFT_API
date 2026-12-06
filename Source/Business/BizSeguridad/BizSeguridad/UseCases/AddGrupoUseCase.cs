using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Alta de un grupo con sus permisos. Un grupo nuevo no tiene usuarios: no puede cambiar quién es administrador.</summary>
public class AddGrupoUseCase(IGrupoRepository grupoRepository, ValidadorAccesos validador)
{
    public async Task<Result<GrupoDetalle>> ExecuteAsync(AltaGrupoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result<GrupoDetalle>.Failure(Errors.Generales.UsuarioRequerido);

        var validacion = await validador.ValidarGrupoAsync(comando.PermisoIds, ct);
        if (!validacion.IsSuccess)
            return validacion.ToFailure<GrupoDetalle>();

        // Un solo agregado: el repositorio inserta el grupo y sus permisos en un único SaveChanges.
        var alta = await grupoRepository.AddAsync(comando, ct);
        return alta.IsSuccess
            ? await grupoRepository.GetDetalleAsync(alta.Value, ct)
            : alta.ToFailure<GrupoDetalle>();
    }
}
