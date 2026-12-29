using BizCore.Paginacion;
using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;

namespace BizListaPrecio.UseCases;

/// <summary>Precios de una lista, paginados y con filtro opcional por código o descripción del artículo.</summary>
public class GetPreciosListaUseCase(IListaPrecioRepository listas, IPrecioRepository precios)
{
    public async Task<Result<Pagina<PrecioLista>>> ExecuteAsync(FiltroPrecios filtro, CancellationToken ct)
    {
        if (!ReglasPaginacion.EsValida(filtro.NumeroPagina, filtro.TamanioPagina))
            return Result<Pagina<PrecioLista>>.Failure(Errors.Generales.ParametrosInvalidos);

        var lista = await listas.GetByIdAsync(filtro.ListaPrecioId, ct);
        return lista.IsSuccess
            ? Result<Pagina<PrecioLista>>.Success(await precios.GetPaginaAsync(filtro with { Texto = filtro.Texto.Trim() }, ct))
            : lista.ToFailure<Pagina<PrecioLista>>();
    }
}
