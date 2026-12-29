using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Una sucursal vigente.</summary>
public class GetSucursalUseCase(ISucursalRepository sucursalRepository)
{
    public Task<Result<Sucursal>> ExecuteAsync(int id, CancellationToken ct) => sucursalRepository.GetByIdAsync(id, ct);
}
