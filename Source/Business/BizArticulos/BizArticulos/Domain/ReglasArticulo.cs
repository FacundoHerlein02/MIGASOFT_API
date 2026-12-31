using BizArticulos.Commands;
using BizCore.Results;
using BizImpuestos.Domain;

namespace BizArticulos.Domain;

/// <summary>Reglas puras de la ficha del artículo y sus códigos.</summary>
public static class ReglasArticulo
{
    /// <summary>
    /// Saca espacios de los textos y pasa el tipo a mayúscula, para comparar y guardar igual que los Ids sembrados.
    /// Se aplica antes de buscar duplicados.
    /// </summary>
    public static DatosArticulo Normalizar(DatosArticulo datos) => datos with
    {
        Codigo = datos.Codigo.Trim(),
        Descripcion = datos.Descripcion.Trim(),
        ArticuloTipoId = datos.ArticuloTipoId.Trim().ToUpperInvariant(),
        TratamientoIVA = datos.TratamientoIVA?.ToUpperInvariant(),
        Codigos = [.. datos.Codigos.Select(c => c with { Codigo = c.Codigo.Trim() })]
    };

    /// <summary>Un servicio no controla stock, y un mismo código no se carga dos veces en el artículo.</summary>
    public static Result ValidarDatos(DatosArticulo datos)
    {
        var notificacion = new Notificacion();

        if (datos.ArticuloTipoId == TiposArticulo.Servicio && datos.ControlaStock)
            notificacion.Agregar(Errors.Articulos.ServicioControlaStock);

        // Sin distinguir mayúsculas: así compara el índice único de la base.
        foreach (var repetido in datos.Codigos.GroupBy(c => c.Codigo, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            notificacion.Agregar(Errors.Articulos.CodigoBarrasRepetido(repetido.Key));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }

    /// <summary>
    /// Lo exento y lo no gravado no llevan IVA: su alícuota tiene que ser de 0 %. porcentaje null = la alícuota no existe,
    /// que se informa aparte.
    /// </summary>
    public static Result ValidarTratamiento(string tratamientoIva, decimal? porcentaje) =>
        tratamientoIva != TratamientosIVA.Gravado && porcentaje is > 0
            ? Result.Failure(Errors.Articulos.SinIvaConAlicuota)
            : Result.Success();

    /// <summary>
    /// Cada Id de código que mandó la UI tiene que ser un código actual de este artículo y no puede repetirse.
    /// Id 0 = código nuevo: no se chequea.
    /// </summary>
    public static Result ValidarPertenencia(IEnumerable<int> codigosActuales, IEnumerable<int> codigosPedidos)
    {
        var validos = codigosActuales.ToHashSet();
        var notificacion = new Notificacion();

        foreach (var grupo in codigosPedidos.Where(id => id > 0).GroupBy(id => id))
            if (grupo.Count() > 1 || !validos.Contains(grupo.Key))
                notificacion.Agregar(Errors.Articulos.FilaInvalida(grupo.Key));

        return notificacion.TieneErrores ? notificacion.ToFailure() : Result.Success();
    }
}
