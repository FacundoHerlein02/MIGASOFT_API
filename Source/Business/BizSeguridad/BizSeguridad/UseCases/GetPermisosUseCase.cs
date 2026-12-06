using BizCore.Results;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Catálogo de permisos vigentes, para armar las pantallas de grupos y de accesos de un usuario.</summary>
public class GetPermisosUseCase(IPermisoRepository permisoRepository)
{
    public async Task<Result<IReadOnlyList<PermisoItem>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<PermisoItem>>.Success(await permisoRepository.GetAllAsync(ct));
}
