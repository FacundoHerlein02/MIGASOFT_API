using ApiWeb.Autenticacion;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Seguridad;
using BizSeguridad.Domain;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Seguridad;

/// <summary>Catálogo de permisos. Solo lectura: los permisos se cargan por script porque cada uno viene con código.</summary>
[Route("MIGASOFT/permisos")]
[ApiController]
public class PermisosController(GetPermisosUseCase getPermisosUseCase) : ControllerBase
{
    /// <summary>Devuelve los permisos vigentes, ordenados por módulo y código.</summary>
    [HttpGet(Name = "ListPermisos")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getPermisosUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(GrupoPresenter.PresentPermisos, "Permisos.");
    }
}
