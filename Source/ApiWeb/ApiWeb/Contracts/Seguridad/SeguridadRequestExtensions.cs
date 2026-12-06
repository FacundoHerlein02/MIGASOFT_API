using BizSeguridad.Commands;
using BizSeguridad.Domain;

namespace ApiWeb.Contracts.Seguridad;

/// <summary>Traduce los requests de seguridad a los comandos de los casos de uso. El Id viene de la ruta.</summary>
public static class SeguridadRequestExtensions
{
    public static AltaUsuarioCommand ToCommand(this AddUsuarioRequest request) => new(
        request.UserId, request.NombreUsuario, request.Nombre, request.Apellido, request.Email,
        request.GrupoIds, Excepciones(request.Excepciones));

    public static ModificacionUsuarioCommand ToCommand(this UpdateUsuarioRequest request, int id) => new(
        request.UserId, id, request.RowVersion, request.NombreUsuario, request.Nombre, request.Apellido, request.Email, request.Activo,
        request.GrupoIds, Excepciones(request.Excepciones));

    public static AltaGrupoCommand ToCommand(this AddGrupoRequest request) => new(
        request.UserId, request.Codigo, request.Nombre, request.Descripcion, request.PermisoIds);

    public static ModificacionGrupoCommand ToCommand(this UpdateGrupoRequest request, int id) => new(
        request.UserId, id, request.RowVersion, request.Nombre, request.Descripcion, request.Activo, request.PermisoIds);

    private static IReadOnlyList<ExcepcionPermiso> Excepciones(IReadOnlyList<ExcepcionPermisoRequest> excepciones) =>
        [.. excepciones.Select(e => new ExcepcionPermiso(e.PermisoId, e.Permitido))];
}
