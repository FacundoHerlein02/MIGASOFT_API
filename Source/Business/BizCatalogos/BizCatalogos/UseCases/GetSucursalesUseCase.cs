using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Sucursales vigentes.</summary>
public class GetSucursalesUseCase(ISucursalRepository sucursalRepository)
{
    public async Task<Result<IReadOnlyList<Sucursal>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<Sucursal>>.Success(await sucursalRepository.GetVigentesAsync(ct));
}
