using BizCatalogos.Commands;

namespace ApiWeb.Contracts.Catalogos;

/// <summary>Traduce los requests de catálogos a los comandos de los casos de uso. El Id viene de la ruta.</summary>
public static class CatalogosRequestExtensions
{
    public static AltaSucursalCommand ToCommand(this AddSucursalRequest request, int usuarioId) => new(
        usuarioId, request.Codigo, request.Descripcion, request.Prefijo);

    public static ModificacionSucursalCommand ToCommand(this UpdateSucursalRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Codigo, request.Descripcion, request.Prefijo);

    public static AltaLocalidadCommand ToCommand(this AddLocalidadRequest request, int usuarioId) => new(
        usuarioId, request.ProvinciaId, request.Nombre);

    // El validador ya exigió Activo.
    public static ModificacionLocalidadCommand ToCommand(this UpdateLocalidadRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.Nombre, request.Activo!.Value);
}
