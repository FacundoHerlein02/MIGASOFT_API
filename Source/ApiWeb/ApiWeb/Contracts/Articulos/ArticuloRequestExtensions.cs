using BizArticulos.Commands;

namespace ApiWeb.Contracts.Articulos;

/// <summary>Traducción de los requests de artículo a los comandos de los casos de uso.</summary>
public static class ArticuloRequestExtensions
{
    // En el alta todo código es nuevo: el Id que mande la UI se ignora.
    public static AltaArticuloCommand ToCommand(this AddArticuloRequest request, int usuarioId) =>
        new(usuarioId, request.ToDatos(conIds: false));

    /// <summary>El Id del artículo viene de la ruta, no del body.</summary>
    public static ModificacionArticuloCommand ToCommand(this UpdateArticuloRequest request, int usuarioId, int articuloId) =>
        new(usuarioId, articuloId, request.RowVersion, request.ToDatos(conIds: true));

    private static DatosArticulo ToDatos(this IDatosArticuloRequest request, bool conIds) => new(
        request.Codigo,
        request.Descripcion,
        request.ArticuloTipoId,
        request.UnidadMedidaId,
        request.ControlaStock,
        request.AlicuotaIVAId,
        request.Activo,
        [.. request.Codigos.Select(c => new DatosCodigoArticulo(conIds ? c.Id ?? 0 : 0, c.Codigo, c.EsInterno, c.Activo))],
        request.TratamientoIVA);
}
