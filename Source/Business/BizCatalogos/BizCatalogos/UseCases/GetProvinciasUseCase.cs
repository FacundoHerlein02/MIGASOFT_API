using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Provincias activas, para elegir una localidad.</summary>
public class GetProvinciasUseCase(ICatalogosGeneralesRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<Provincia>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<Provincia>>.Success(await catalogosRepository.GetProvinciasAsync(ct));
}
