using BizCore.Results;
using BizSeguridad.Interfaces;
using BizSeguridad.QueryResults;

namespace BizSeguridad.UseCases;

/// <summary>Detalle de un grupo con sus permisos y cuántos usuarios tiene.</summary>
public class GetGrupoUseCase(IGrupoRepository grupoRepository)
{
    public Task<Result<GrupoDetalle>> ExecuteAsync(int id, CancellationToken ct) => grupoRepository.GetDetalleAsync(id, ct);
}
