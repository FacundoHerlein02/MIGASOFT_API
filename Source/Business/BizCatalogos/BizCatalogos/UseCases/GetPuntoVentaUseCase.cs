using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Un punto de venta sin baja, activo o no.</summary>
public class GetPuntoVentaUseCase(IPuntoVentaRepository puntosVenta)
{
    public Task<Result<PuntoVenta>> ExecuteAsync(int id, CancellationToken ct) => puntosVenta.GetByIdAsync(id, ct);
}
