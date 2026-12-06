using BizCore.Interfaces;
using BizCore.Results;
using BizSeguridad.Commands;
using BizSeguridad.Interfaces;

namespace BizSeguridad.UseCases;

/// <summary>
/// Baja lógica de un grupo. Solo sin usuarios: así nadie pierde permisos sin darse cuenta. Se vuelve a contar con el
/// bloqueo de seguridad tomado, para que nadie sume un usuario al grupo mientras se lo da de baja.
/// </summary>
public class DeleteGrupoUseCase(IUnitOfWork unitOfWork, IGrupoRepository grupoRepository, IBloqueoSeguridad bloqueo)
{
    public async Task<Result> ExecuteAsync(BajaGrupoCommand comando, CancellationToken ct)
    {
        if (comando.UserId <= 0)
            return Result.Failure(Errors.Generales.UsuarioRequerido);

        if (comando.RowVersion.Length == 0)
            return Result.Failure(Errors.Generales.VersionRequerida);

        var actual = await grupoRepository.GetDetalleAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        return await unitOfWork.ExecuteInTransactionAsync<Result>(async token =>
        {
            await bloqueo.BloquearAsync(token);

            var grupo = await grupoRepository.GetDetalleAsync(comando.Id, token);
            if (!grupo.IsSuccess)
                return grupo;
            if (grupo.Value!.CantidadUsuarios > 0)
                return Result.Failure(Errors.Seguridad.GrupoConUsuarios);

            return await grupoRepository.SoftDeleteAsync(comando.UserId, comando.Id, comando.RowVersion, token);
        }, ct);
    }
}
