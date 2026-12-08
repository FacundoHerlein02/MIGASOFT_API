using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Seguridad;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ApiWeb.Controllers.Seguridad;

/// <summary>
/// Inicio de sesión, renovación del token, sesión actual y logout. Solo orquesta: las reglas están en los casos de uso.
/// </summary>
[Route("MIGASOFT/sesiones")]
[ApiController]
public class SesionesController(
    AddSesionUseCase addSesionUseCase,
    AddRenovacionSesionUseCase addRenovacionSesionUseCase,
    DeleteSesionUseCase deleteSesionUseCase,
    SesionActual sesionActual) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>
    /// Inicia sesión. Devuelve el token de acceso, el refresh token y el usuario con sus permisos.
    /// Usuario o clave incorrectos → 401 SEG_CREDENCIALES_INVALIDAS; bloqueado → 401 SEG_USUARIO_BLOQUEADO;
    /// demasiados intentos desde la misma IP → 429.
    /// </summary>
    [HttpPost(Name = "AddSesion")]
    [AllowAnonymous]
    [EnableRateLimiting(AutenticacionExtensions.PoliticaIngreso)]
    public async Task<ActionResult> Add([FromBody] AddSesionRequest request, CancellationToken ct)
    {
        var resultado = await addSesionUseCase.ExecuteAsync(request.ToCommand(Ip), ct);
        return resultado.ToCreatedResult("GetSesionActual", _ => new { }, SesionPresenter.Present, "Sesión iniciada.");
    }

    /// <summary>
    /// Renueva el token de acceso con el refresh token. Devuelve un token de acceso y un refresh token nuevos: el que
    /// llegó deja de servir, y la sesión vence a la misma hora que antes. Reusar un refresh token ya usado cierra la
    /// sesión. Token inválido, usado, vencido o de una sesión cerrada → 401 SEG_SESION_INVALIDA.
    /// </summary>
    [HttpPost("renovaciones", Name = "AddRenovacionSesion")]
    [AllowAnonymous]
    [EnableRateLimiting(AutenticacionExtensions.PoliticaIngreso)]
    public async Task<ActionResult> AddRenovacion([FromBody] AddRenovacionSesionRequest request, CancellationToken ct)
    {
        var resultado = await addRenovacionSesionUseCase.ExecuteAsync(request.ToCommand(Ip), ct);
        return resultado.ToCreatedResult("GetSesionActual", _ => new { }, SesionPresenter.Present, "Sesión renovada.");
    }

    /// <summary>El usuario de la sesión del token, con sus permisos. Sin token válido → 401 SEG_SESION_INVALIDA.</summary>
    [HttpGet("actual", Name = "GetSesionActual")]
    [PermitidoConClaveTemporal]
    [Authorize]
    public ActionResult GetActual() => sesionActual.Obtener().ToActionResult(SesionPresenter.PresentActual, "Sesión actual.");

    /// <summary>
    /// Cierra la sesión del token (logout): el token de acceso y el refresh token dejan de servir al instante.
    /// Las otras sesiones del usuario siguen abiertas.
    /// </summary>
    [HttpDelete("actual", Name = "DeleteSesionActual")]
    [PermitidoConClaveTemporal]
    [Authorize]
    public async Task<ActionResult> DeleteActual(CancellationToken ct)
    {
        var sesion = sesionActual.Obtener();
        if (!sesion.IsSuccess)
            return sesion.ToActionResult();

        var resultado = await deleteSesionUseCase.ExecuteAsync(sesion.Value!.SesionId, sesion.Value.UsuarioId, Ip, ct);
        return resultado.ToActionResult("Sesión cerrada.");
    }
}
