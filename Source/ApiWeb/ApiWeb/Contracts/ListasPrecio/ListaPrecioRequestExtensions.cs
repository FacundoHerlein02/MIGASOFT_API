using BizListaPrecio.Commands;

namespace ApiWeb.Contracts.ListasPrecio;

/// <summary>Traduce los requests a los comandos de los casos de uso. Los validadores ya exigieron lo obligatorio.</summary>
public static class ListaPrecioRequestExtensions
{
    public static AltaListaPrecioCommand ToCommand(this AddListaPrecioRequest request, int usuarioId) => new(
        usuarioId, request.Codigo, request.Descripcion, request.MonedaId, request.EsPredeterminada);

    public static ModificacionListaPrecioCommand ToCommand(this UpdateListaPrecioRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.RowVersion, request.Codigo, request.Descripcion, request.Activo!.Value, request.EsPredeterminada!.Value);

    public static AltaPreciosCommand ToCommand(this AddPreciosRequest request, int usuarioId, int listaPrecioId) => new(
        usuarioId, listaPrecioId, [.. request.Precios.Select(p => new PrecioNuevo(p.ArticuloId, p.Precio!.Value))]);

    public static ModificacionPreciosCommand ToCommand(this UpdatePreciosRequest request, int usuarioId, int listaPrecioId) => new(
        usuarioId, listaPrecioId, [.. request.Precios.Select(p => new PrecioModificado(p.DetalleId, p.Precio!.Value, p.RowVersion))]);
}
