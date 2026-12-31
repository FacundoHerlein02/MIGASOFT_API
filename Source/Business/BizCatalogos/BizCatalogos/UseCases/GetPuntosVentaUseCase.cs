using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Puntos de venta sin baja. Los inactivos se piden aparte, para administrarlos.</summary>
public class GetPuntosVentaUseCase(IPuntoVentaRepository puntosVenta)
{
    public async Task<Result<IReadOnlyList<PuntoVenta>>> ExecuteAsync(bool incluirInactivos, CancellationToken ct) =>
        Result<IReadOnlyList<PuntoVenta>>.Success(await puntosVenta.GetAllAsync(incluirInactivos, ct));
}
