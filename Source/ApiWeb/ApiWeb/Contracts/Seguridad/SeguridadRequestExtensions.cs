using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.QueryResults;

namespace ApiWeb.Contracts.Seguridad;

/// <summary>Traduce los requests de seguridad a los comandos de los casos de uso. El Id viene de la ruta.</summary>
public static class SeguridadRequestExtensions
{
    public static AltaUsuarioCommand ToCommand(this AddUsuarioRequest request, int usuarioId) => new(
        usuarioId, request.NombreUsuario, request.Nombre, request.Apellido, request.Email,
        request.GrupoIds, Excepciones(request.Excepciones));

    public static ModificacionUsuarioCommand ToCommand(this UpdateUsuarioRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.RowVersion, request.NombreUsuario, request.Nombre, request.Apellido, request.Email, request.Activo,
        request.GrupoIds, Excepciones(request.Excepciones));

    public static AltaGrupoCommand ToCommand(this AddGrupoRequest request, int usuarioId) => new(
        usuarioId, request.Codigo, request.Nombre, request.Descripcion, request.PermisoIds);

    public static ModificacionGrupoCommand ToCommand(this UpdateGrupoRequest request, int usuarioId, int id) => new(
        usuarioId, id, request.RowVersion, request.Nombre, request.Descripcion, request.Activo, request.PermisoIds);

    public static IngresoCommand ToCommand(this AddSesionRequest request, string? ip) => new(
        request.NombreUsuario, request.Clave, ip, request.Cliente);

    public static RenovacionCommand ToCommand(this AddRenovacionSesionRequest request, string? ip) => new(request.RefreshToken, ip);

    // Quién cambia la clave sale del token (la sesión), nunca del request.
    public static CambioClaveCommand ToCommand(this UpdateClaveRequest request, SesionVigente sesion, string? ip) => new(
        sesion.UsuarioId, sesion.SesionId, sesion.NombreUsuario, request.ClaveActual, request.ClaveNueva, ip);

    private static IReadOnlyList<ExcepcionPermiso> Excepciones(IReadOnlyList<ExcepcionPermisoRequest> excepciones) =>
        [.. excepciones.Select(e => new ExcepcionPermiso(e.PermisoId, e.Permitido))];
}
