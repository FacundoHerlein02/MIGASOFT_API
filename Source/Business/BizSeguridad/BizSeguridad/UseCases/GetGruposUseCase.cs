using BizCore.Results;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Grupos vigentes, activos e inactivos. Son pocos: no necesitan búsqueda ni paginación.</summary>
public class GetGruposUseCase(IGrupoRepository grupoRepository)
{
    public async Task<Result<IReadOnlyList<GrupoResumen>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<GrupoResumen>>.Success(await grupoRepository.GetAllAsync(ct));
}
