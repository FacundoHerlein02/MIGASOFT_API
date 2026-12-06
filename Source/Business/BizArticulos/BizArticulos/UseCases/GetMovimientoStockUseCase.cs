using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Un documento de stock con sus líneas. 404 si no existe o no es un documento de stock.</summary>
public class GetMovimientoStockUseCase(IMovimientoStockRepository movimientoRepository)
{
    public async Task<Result<MovimientoStockDetalle>> ExecuteAsync(int documentoId, CancellationToken ct) =>
        await movimientoRepository.GetDetalleAsync(documentoId, ct) is { } detalle
            ? Result<MovimientoStockDetalle>.Success(detalle)
            : Result<MovimientoStockDetalle>.Failure(Errors.Articulos.MovimientoNoEncontrado);
}
