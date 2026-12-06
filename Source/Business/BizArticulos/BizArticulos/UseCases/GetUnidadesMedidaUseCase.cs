using BizArticulos.Entities;
using BizArticulos.Interfaces;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Unidades de medida vigentes para elegir en el alta de artículos.</summary>
public class GetUnidadesMedidaUseCase(ICatalogosArticuloRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<UnidadMedida>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<UnidadMedida>>.Success(await catalogosRepository.GetUnidadesMedidaAsync(ct));
}
