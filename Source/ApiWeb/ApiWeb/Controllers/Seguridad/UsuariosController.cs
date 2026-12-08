using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Seguridad;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ApiWeb.Controllers.Seguridad;

/// <summary>
/// ABM de los usuarios del sistema con sus grupos y sus excepciones de permisos. Solo orquesta: las reglas
/// (SISTEMA, autobaja, último administrador) están en los casos de uso. También el cambio de la propia clave, el
/// reseteo de clave y el cierre de sesiones de un usuario (estos dos exigen USUARIOS_ADMINISTRAR).
/// </summary>
[Route("MIGASOFT/usuarios")]
[ApiController]
public class UsuariosController(
    GetUsuarioUseCase getUsuarioUseCase,
    BrowseUsuariosUseCase browseUsuariosUseCase,
    GetPermisosUsuarioUseCase getPermisosUsuarioUseCase,
    AddUsuarioUseCase addUsuarioUseCase,
    UpdateUsuarioUseCase updateUsuarioUseCase,
    DeleteUsuarioUseCase deleteUsuarioUseCase,
    UpdateClaveUseCase updateClaveUseCase,
    AddReseteoClaveUseCase addReseteoClaveUseCase,
    DeleteSesionesUsuarioUseCase deleteSesionesUsuarioUseCase,
    GetMenuUseCase getMenuUseCase,
    SesionActual sesionActual) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Devuelve un usuario con sus grupos y sus excepciones.</summary>
    [HttpGet("{id:int}", Name = "GetUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getUsuarioUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(UsuarioPresenter.Present, "Usuario encontrado.");
    }

    /// <summary>Busca usuarios activos e inactivos por nombre de usuario, nombre o apellido.</summary>
    /// <param name="q">Texto a buscar (mínimo 2 caracteres).</param>
    /// <param name="limite">Cantidad máxima de resultados (hasta 100).</param>
    [HttpGet("buscar", Name = "SearchUsuarios")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Search([FromQuery] string? q, [FromQuery] int limite, CancellationToken ct)
    {
        var resultado = await browseUsuariosUseCase.ExecuteAsync(new BusquedaUsuariosCommand(q ?? string.Empty, limite), ct);
        return resultado.ToActionResult(UsuarioPresenter.PresentResumenes, "Usuarios encontrados.");
    }

    /// <summary>Todo el catálogo de permisos visto desde el usuario: si lo termina teniendo y de dónde le viene.</summary>
    [HttpGet("{id:int}/permisos", Name = "ListPermisosUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> ListPermisos([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getPermisosUsuarioUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(UsuarioPresenter.PresentPermisos, "Permisos del usuario.");
    }

    /// <summary>Da de alta un usuario sin clave: no puede ingresar hasta que se le asigne una temporal.</summary>
    [HttpPost(Name = "AddUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Add([FromBody] AddUsuarioRequest request, CancellationToken ct)
    {
        var resultado = await addUsuarioUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetUsuario", u => new { id = u.Id }, UsuarioPresenter.Present, "Usuario creado.");
    }

    /// <summary>
    /// Deja el usuario con el estado enviado: datos, activo, grupos y excepciones (lo que no viene se quita).
    /// Desactivarlo le cierra las sesiones.
    /// </summary>
    [HttpPut("{id:int}", Name = "UpdateUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateUsuarioRequest request, CancellationToken ct)
    {
        var resultado = await updateUsuarioUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(UsuarioPresenter.Present, "Usuario actualizado.");
    }

    /// <summary>Da de baja (lógica) un usuario y le cierra las sesiones. Su nombre de usuario no se reutiliza.</summary>
    /// <param name="id">Id del usuario.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteUsuarioUseCase.ExecuteAsync(new BajaUsuarioCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Usuario dado de baja.");
    }

    /// <summary>
    /// El menú del usuario de la sesión: las opciones que permiten sus permisos efectivos, en árbol y ordenadas. Una
    /// carpeta sin nada visible adentro no viene. Ocultar una opción es UX: la API controla el permiso en cada acción.
    /// </summary>
    [HttpGet("actual/menu", Name = "GetMenuUsuarioActual")]
    [Authorize]
    public async Task<ActionResult> GetMenuActual(CancellationToken ct)
    {
        var sesion = sesionActual.Obtener();
        if (!sesion.IsSuccess)
            return sesion.ToActionResult();

        var resultado = await getMenuUseCase.ExecuteAsync(sesion.Value!.Permisos, ct);
        return resultado.ToActionResult(MenuPresenter.Present);
    }

    /// <summary>
    /// Cambia la clave del usuario de la sesión (también la temporal de un reseteo). Pide la actual. Cierra las otras
    /// sesiones del usuario y devuelve un token de acceso nuevo para esta: el anterior deja de servir.
    /// Actual incorrecta → 422 SEG_CLAVE_ACTUAL_INCORRECTA (cuenta como intento fallido y puede bloquear);
    /// la nueva tiene que cumplir la política y ser distinta de la actual → 400.
    /// </summary>
    [HttpPut("actual/clave", Name = "UpdateClaveUsuarioActual")]
    [Authorize]
    [PermitidoConClaveTemporal]
    [EnableRateLimiting(AutenticacionExtensions.PoliticaIngreso)]
    public async Task<ActionResult> UpdateClaveActual([FromBody] UpdateClaveRequest request, CancellationToken ct)
    {
        var sesion = sesionActual.Obtener();
        if (!sesion.IsSuccess)
            return sesion.ToActionResult();

        var resultado = await updateClaveUseCase.ExecuteAsync(request.ToCommand(sesion.Value!, Ip), ct);
        return resultado.ToActionResult(SesionPresenter.PresentClaveCambiada, "Clave cambiada.");
    }

    /// <summary>
    /// Resetea la clave de un usuario: genera una temporal y la devuelve una sola vez. El usuario la tiene que cambiar al
    /// entrar; además queda desbloqueado y se le cierran todas las sesiones. Exige USUARIOS_ADMINISTRAR.
    /// </summary>
    /// <param name="id">Id del usuario.</param>
    [HttpPost("{id:int}/reseteos-clave", Name = "AddReseteoClave")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> AddReseteoClave([FromRoute] int id, CancellationToken ct)
    {
        var sesion = sesionActual.Obtener();
        if (!sesion.IsSuccess)
            return sesion.ToActionResult();

        var resultado = await addReseteoClaveUseCase.ExecuteAsync(id, sesion.Value!.UsuarioId, Ip, null, ct);
        return resultado.ToCreatedResult("GetUsuario", t => new { id = t.UsuarioId }, SesionPresenter.PresentClaveTemporal,
            "Clave reseteada. Pasásela al usuario: no se vuelve a mostrar.");
    }

    /// <summary>
    /// Cierra todas las sesiones de un usuario (p. ej. le robaron la notebook): sus tokens dejan de servir al instante.
    /// La clave no cambia. Exige USUARIOS_ADMINISTRAR.
    /// </summary>
    /// <param name="id">Id del usuario.</param>
    [HttpDelete("{id:int}/sesiones", Name = "DeleteSesionesUsuario")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> DeleteSesiones([FromRoute] int id, CancellationToken ct)
    {
        var sesion = sesionActual.Obtener();
        if (!sesion.IsSuccess)
            return sesion.ToActionResult();

        var resultado = await deleteSesionesUsuarioUseCase.ExecuteAsync(id, sesion.Value!.UsuarioId, Ip, ct);
        return resultado.ToActionResult("Sesiones cerradas.");
    }
}
