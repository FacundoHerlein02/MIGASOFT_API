using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Una localidad sin baja, activa o no.</summary>
public class GetLocalidadUseCase(ILocalidadRepository localidadRepository)
{
    public Task<Result<Localidad>> ExecuteAsync(int id, CancellationToken ct) => localidadRepository.GetByIdAsync(id, ct);
}
