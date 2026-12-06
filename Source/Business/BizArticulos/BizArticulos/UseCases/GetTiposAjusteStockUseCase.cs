using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Tipos de ajuste que se pueden cargar a mano (ingreso, egreso, merma).</summary>
public class GetTiposAjusteStockUseCase(IMovimientoStockRepository movimientoRepository)
{
    public async Task<Result<IReadOnlyList<TipoMovimientoStock>>> ExecuteAsync(CancellationToken ct) =>
        Result<IReadOnlyList<TipoMovimientoStock>>.Success(await movimientoRepository.GetTiposAjusteAsync(ct));
}
