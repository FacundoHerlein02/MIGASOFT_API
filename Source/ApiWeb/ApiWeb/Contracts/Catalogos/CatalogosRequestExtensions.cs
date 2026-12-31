using BizCatalogos.Commands;

namespace ApiWeb.Contracts.Catalogos;

/// <summary>Traduce los requests de catálogos a los comandos de los casos de uso. El Id viene de la ruta.</summary>
public static class CatalogosRequestExtensions
{
    public static AltaSucursalCommand ToCommand(this AddSucursalRequest request, int usuarioId) => new(
        usuarioId, request.Codigo, request.Descripcion, request.Prefijo, request.PuntoVentaId, request.ClienteConsumidorFinalId);

    public static ModificacionSucursalCommand ToCommand(this UpdateSucursalRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Codigo, request.Descripcion, request.Prefijo, request.PuntoVentaId, request.ClienteConsumidorFinalId,
        request.RowVersion);

    // El validador ya exigió un número de 1 a 9999 y, en la modificación, Activo.
    public static AltaPuntoVentaCommand ToCommand(this AddPuntoVentaRequest request, int usuarioId) => new(
        usuarioId, (short)request.Numero, request.Descripcion);

    public static ModificacionPuntoVentaCommand ToCommand(this UpdatePuntoVentaRequest request, int usuarioId, int id) => new(
        usuarioId, id, (short)request.Numero, request.Descripcion, request.Activo!.Value, request.RowVersion);

    public static AltaLocalidadCommand ToCommand(this AddLocalidadRequest request, int usuarioId) => new(
        usuarioId, request.ProvinciaId, request.Nombre);

    // El validador ya exigió Activo.
    public static ModificacionLocalidadCommand ToCommand(this UpdateLocalidadRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Nombre, request.Activo!.Value, request.RowVersion);
}
