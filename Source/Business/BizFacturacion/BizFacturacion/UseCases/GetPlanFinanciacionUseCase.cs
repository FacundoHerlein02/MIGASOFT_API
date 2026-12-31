using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Un plan de financiación sin baja, activo o no.</summary>
public class GetPlanFinanciacionUseCase(IPlanFinanciacionRepository planes)
{
    public Task<Result<PlanFinanciacion>> ExecuteAsync(int id, CancellationToken ct) => planes.GetByIdAsync(id, ct);
}
