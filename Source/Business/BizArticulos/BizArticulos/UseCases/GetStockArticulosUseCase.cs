using BizArticulos.Commands;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Paginacion;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Stock por sucursal y artículo, paginado.</summary>
public class GetStockArticulosUseCase(IConsultasStockRepository consultas)
{
    public async Task<Result<Pagina<StockArticulo>>> ExecuteAsync(FiltroStock filtro, CancellationToken ct) =>
        ReglasPaginacion.EsValida(filtro.NumeroPagina, filtro.TamanioPagina)
            ? Result<Pagina<StockArticulo>>.Success(await consultas.GetStockAsync(filtro, ct))
            : Result<Pagina<StockArticulo>>.Failure(Errors.Generales.ParametrosInvalidos);
}
