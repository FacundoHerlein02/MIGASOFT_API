using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;

namespace BizListaPrecio.UseCases;

/// <summary>
/// Cambia precios ya cargados. Todo o nada: si otro usuario modificó alguno, no guarda ninguno y nombra cada artículo en
/// conflicto. No toca la cabecera, así dos usuarios pueden editar precios distintos de la misma lista.
/// </summary>
public class UpdatePreciosUseCase(IListaPrecioRepository listas, IPrecioRepository precios)
{
    public async Task<Result<IReadOnlyList<PrecioLista>>> ExecuteAsync(ModificacionPreciosCommand comando, CancellationToken ct)
    {
        var lista = await listas.GetByIdAsync(comando.ListaPrecioId, ct);
        if (!lista.IsSuccess)
            return lista.ToFailure<IReadOnlyList<PrecioLista>>();

        int[] ids = [.. comando.Precios.Select(p => p.DetalleId)];
        var actuales = (await precios.GetPorIdsAsync(comando.ListaPrecioId, ids, ct)).ToDictionary(p => p.DetalleId);

        var notificacion = new Notificacion();
        foreach (var precio in comando.Precios)
        {
            if (!actuales.TryGetValue(precio.DetalleId, out var actual))
                notificacion.Agregar(Errors.ListasPrecio.PrecioNoEncontrado);
            else if (!actual.RowVersion.AsSpan().SequenceEqual(precio.RowVersion))
                notificacion.Agregar(Errors.ListasPrecio.PrecioModificado(actual.Codigo));
        }

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<IReadOnlyList<PrecioLista>>();

        // El repositorio vuelve a comparar la versión al guardar: alguien pudo cambiar un precio recién.
        var guardado = await precios.UpdateAsync(comando.UserId, comando.ListaPrecioId, comando.Precios, ct);
        return guardado.IsSuccess
            ? Result<IReadOnlyList<PrecioLista>>.Success(await precios.GetPorIdsAsync(comando.ListaPrecioId, ids, ct))
            : guardado.ToFailure<IReadOnlyList<PrecioLista>>();
    }
}
