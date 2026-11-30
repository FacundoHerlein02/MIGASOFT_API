using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.Interfaces;

namespace BizEnvases.UseCases;

/// <summary>Modificación de código y descripción de un envase, protegida por su RowVersion. Devuelve la versión nueva.</summary>
public class UpdateEnvaseUseCase(
    IReadOnlyRepository<Envase, int> lecturaRepository,
    IGenericRepository<Envase> envaseRepository,
    IReferenciasEnvase referencias)
{
    public async Task<Result<Envase>> ExecuteAsync(ModificacionEnvaseCommand comando, CancellationToken ct)
    {
        if (comando.RowVersion.Length == 0)
            return Result<Envase>.Failure(Errors.Generales.VersionRequerida);

        // Se chequea aparte para distinguir 404 (no existe o está borrado) de 409 (lo modificó otro usuario).
        var actual = await lecturaRepository.GetByIdAsync(comando.EnvaseId, ct);
        if (!actual.IsSuccess)
            return actual;

        var envase = new Envase
        {
            Id = comando.EnvaseId,
            Codigo = comando.Codigo.Trim(),
            Descripcion = comando.Descripcion.Trim(),
            UpdatedUserId = comando.UserId,
            RowVersion = comando.RowVersion
        };

        if (await referencias.ExisteCodigoAsync(envase.Codigo, envase.Id, ct))
            return Result<Envase>.Failure(Errors.Envases.CodigoDuplicado);

        return await envaseRepository.UpdateAsync(envase, ct);
    }
}
