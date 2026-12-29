using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;

namespace BizListaPrecio.UseCases;

/// <summary>
/// Carga los precios de artículos que todavía no están en la lista. Todo o nada: si alguno no se puede cargar, devuelve
/// todos los problemas juntos y no guarda ninguno.
/// </summary>
public class AddPreciosUseCase(IListaPrecioRepository listas, IPrecioRepository precios)
{
    private const string CampoArticulo = "el artículo";

    public async Task<Result<IReadOnlyList<PrecioLista>>> ExecuteAsync(AltaPreciosCommand comando, CancellationToken ct)
    {
        var lista = await listas.GetByIdAsync(comando.ListaPrecioId, ct);
        if (!lista.IsSuccess)
            return lista.ToFailure<IReadOnlyList<PrecioLista>>();

        int[] articuloIds = [.. comando.Precios.Select(p => p.ArticuloId)];
        var codigos = await precios.GetCodigosArticulosAsync(articuloIds, ct);
        var cargados = await precios.GetPreciosAsync(comando.ListaPrecioId, articuloIds, ct);

        var notificacion = new Notificacion();
        foreach (var id in articuloIds.Where(id => !codigos.ContainsKey(id)))
            notificacion.Agregar(Errors.ListasPrecio.ReferenciaInexistente(CampoArticulo, id));

        foreach (var id in articuloIds.Where(id => codigos.ContainsKey(id) && cargados.ContainsKey(id)))
            notificacion.Agregar(Errors.ListasPrecio.PrecioDuplicado(codigos[id]));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<IReadOnlyList<PrecioLista>>();

        var alta = await precios.AddAsync(comando.UserId, comando.ListaPrecioId, comando.Precios, ct);

        // Quien los cargó necesita el Id y la versión de cada fila para seguir editando.
        return alta.IsSuccess
            ? Result<IReadOnlyList<PrecioLista>>.Success(await precios.GetPorIdsAsync(comando.ListaPrecioId, alta.Value!, ct))
            : alta.ToFailure<IReadOnlyList<PrecioLista>>();
    }
}
