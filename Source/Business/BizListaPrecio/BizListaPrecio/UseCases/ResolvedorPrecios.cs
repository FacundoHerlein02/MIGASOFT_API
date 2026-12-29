using BizCore.Results;
using BizListaPrecio.Commands;
using BizListaPrecio.Domain;
using BizListaPrecio.Interfaces;
using BizListaPrecio.QueryResults;

namespace BizListaPrecio.UseCases;

/// <summary>
/// Qué precio paga un cliente por cada artículo. Es el único lugar que lo decide: la consulta de precios lo usa hoy y la
/// facturación lo va a usar para validar la venta. Primero la lista elegida (o la única que tiene) y, para lo que no está
/// ahí, la predeterminada de la moneda. Lo que no está en ninguna no se vende.
/// </summary>
public class ResolvedorPrecios(
    IListaPrecioRepository listas, IPrecioRepository precios, IClienteListaPrecioRepository listasCliente)
{
    private const string CampoArticulo = "el artículo";
    private const string CampoMoneda = "la moneda";

    /// <summary>Un precio por artículo, en el orden pedido y sin repetir. Si alguno falla, devuelve todos los errores juntos.</summary>
    public async Task<Result<IReadOnlyList<PrecioResuelto>>> ExecuteAsync(ConsultaPreciosCliente consulta, CancellationToken ct)
    {
        int[] articuloIds = [.. consulta.ArticuloIds.Distinct()];
        if (articuloIds.Length is 0 or > ReglasListaPrecio.MaximoPorLote)
            return Result<IReadOnlyList<PrecioResuelto>>.Failure(Errors.Generales.ParametrosInvalidos);

        if (!await listasCliente.ExisteClienteAsync(consulta.ClienteId, ct))
            return Result<IReadOnlyList<PrecioResuelto>>.Failure(Errors.Clientes.NoEncontrado);

        var codigos = await precios.GetCodigosArticulosAsync(articuloIds, ct);

        var notificacion = new Notificacion();
        if (!await listas.ExisteMonedaAsync(consulta.MonedaId, ct))
            notificacion.Agregar(Errors.ListasPrecio.ReferenciaInexistente(CampoMoneda, consulta.MonedaId));

        foreach (var id in articuloIds.Where(id => !codigos.ContainsKey(id)))
            notificacion.Agregar(Errors.ListasPrecio.ReferenciaInexistente(CampoArticulo, id));

        if (notificacion.TieneErrores)
            return notificacion.ToFailure<IReadOnlyList<PrecioResuelto>>();

        var disponibles = await listasCliente.GetListasAsync(consulta.ClienteId, incluirInactivas: false, ct);
        var elegida = ReglasListaPrecio.Elegir(
            [.. disponibles.Where(l => l.MonedaId == consulta.MonedaId).Select(l => l.Id)], consulta.ListaPrecioId);
        if (!elegida.IsSuccess)
            return elegida.ToFailure<IReadOnlyList<PrecioResuelto>>();

        var predeterminadaId = await PredeterminadaIdAsync(consulta.MonedaId, ct);

        var resueltos = new Dictionary<int, PrecioResuelto>();
        foreach (var listaId in new[] { elegida.Value, predeterminadaId }.OfType<int>().Distinct())
        {
            int[] faltan = [.. articuloIds.Where(id => !resueltos.ContainsKey(id))];
            if (faltan.Length == 0)
                break;

            foreach (var (articuloId, precio) in await precios.GetPreciosAsync(listaId, faltan, ct))
                resueltos[articuloId] = new PrecioResuelto(articuloId, precio, listaId, listaId == predeterminadaId);
        }

        foreach (var id in articuloIds.Where(id => !resueltos.ContainsKey(id)))
            notificacion.Agregar(Errors.ListasPrecio.ArticuloSinPrecio(codigos[id]));

        return notificacion.TieneErrores
            ? notificacion.ToFailure<IReadOnlyList<PrecioResuelto>>()
            : Result<IReadOnlyList<PrecioResuelto>>.Success([.. articuloIds.Select(id => resueltos[id])]);
    }

    // Si a futuro cada sucursal tiene la suya, se busca acá primero y la general de la moneda queda de respaldo.
    private async Task<int?> PredeterminadaIdAsync(int monedaId, CancellationToken ct) =>
        (await listas.GetPredeterminadaAsync(monedaId, ct))?.Id;
}
