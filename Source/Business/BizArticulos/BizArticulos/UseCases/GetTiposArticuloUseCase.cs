using BizArticulos.Entities;
using BizArticulos.Interfaces;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Tipos de artículo vigentes para elegir en el alta.</summary>
public class GetTiposArticuloUseCase(ICatalogosArticuloRepository catalogosRepository)
{
    public async Task<Result<IReadOnlyList<ArticuloTipo>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<ArticuloTipo>>.Success(await catalogosRepository.GetTiposAsync(ct));
}
