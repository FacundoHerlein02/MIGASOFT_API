using BizCore.Results;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Planes que se pueden usar en una venta. Los inactivos se piden aparte, para administrarlos.</summary>
public class GetPlanesFinanciacionUseCase(IPlanFinanciacionRepository planes)
{
    public async Task<Result<IReadOnlyList<PlanFinanciacion>>> ExecuteAsync(bool incluirInactivos, CancellationToken ct) =>
        Result<IReadOnlyList<PlanFinanciacion>>.Success(await planes.GetAllAsync(incluirInactivos, ct));
}
