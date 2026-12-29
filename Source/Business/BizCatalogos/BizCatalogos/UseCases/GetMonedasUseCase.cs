using BizCatalogos.Entities;
using BizCatalogos.Interfaces;
using BizCore.Results;

namespace BizCatalogos.UseCases;

/// <summary>Monedas activas, para cuentas corrientes y listas de precio.</summary>
public class GetMonedasUseCase(ICatalogosGeneralesRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<Moneda>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<Moneda>>.Success(await catalogosRepository.GetMonedasAsync(ct));
}
