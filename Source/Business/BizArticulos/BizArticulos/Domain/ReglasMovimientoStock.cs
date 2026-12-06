using BizArticulos.Commands;
using BizArticulos.QueryResults;
using BizCore.Results;

namespace BizArticulos.Domain;

/// <summary>Reglas puras de un movimiento de stock cargado a mano.</summary>
public static class ReglasMovimientoStock
{
    /// <summary>Al menos una línea y una sola línea por artículo.</summary>
    public static Result ValidarLineas(IReadOnlyList<LineaStock> lineas)
    {
        if (lineas.Count == 0)
            return Result.Failure(Errors.Articulos.MovimientoSinLineas);

        var notificacion = new Notificacion();

        foreach (var repetido in lineas.GroupBy(l => l.ArticuloId).Where(g => g.Count() > 1))
            notificacion.Agregar(Errors.Articulos.ArticuloRepetido(repetido.Key));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>
    /// Cada artículo pedido existe, está activo y controla stock. articulos son los que devolvió la base: un Id que no
    /// está ahí no existe o está dado de baja.
    /// </summary>
    public static Result ValidarArticulos(IReadOnlyList<int> articuloIds, IReadOnlyList<ArticuloMovible> articulos)
    {
        var porId = articulos.ToDictionary(a => a.Id);
        var notificacion = new Notificacion();

        foreach (var id in articuloIds)
        {
            if (!porId.TryGetValue(id, out var articulo))
                notificacion.Agregar(Errors.Articulos.ReferenciaInexistente("el artículo", id.ToString()));
            else if (!articulo.Activo)
                notificacion.Agregar(Errors.Articulos.ArticuloInactivo(articulo.Codigo));
            else if (!articulo.ControlaStock)
                notificacion.Agregar(Errors.Articulos.NoControlaStock(articulo.Codigo));
        }

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }
}
