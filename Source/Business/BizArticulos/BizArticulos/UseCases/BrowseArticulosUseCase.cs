using BizArticulos.Commands;
using BizArticulos.Domain;
using BizArticulos.Interfaces;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.UseCases;

/// <summary>Búsqueda de artículos por código, descripción o código de barras exacto (el lector del mostrador), con tope.</summary>
public class BrowseArticulosUseCase(IArticuloRepository articuloRepository)
{
    public async Task<Result<IReadOnlyList<ArticuloResumen>>> ExecuteAsync(BusquedaArticulosCommand comando, CancellationToken ct)
    {
        if (!ReglasBusquedaArticulo.EsValida(comando.Texto, comando.Limite))
            return Result<IReadOnlyList<ArticuloResumen>>.Failure(Errors.Generales.ParametrosInvalidos);

        return Result<IReadOnlyList<ArticuloResumen>>.Success(
            await articuloRepository.BrowseAsync(comando.Texto.Trim(), comando.Limite, ct));
    }
}
