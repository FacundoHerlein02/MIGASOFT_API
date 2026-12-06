using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Un artículo con sus códigos. 404 si no existe o está dado de baja.</summary>
public class GetArticuloUseCase(IArticuloRepository articuloRepository)
{
    public Task<Result<ArticuloDetalle>> ExecuteAsync(int articuloId, CancellationToken ct) =>
        articuloRepository.GetDetalleAsync(articuloId, ct);
}
