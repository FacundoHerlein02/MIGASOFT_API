using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Seguridad;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Seguridad;
using BizSeguridad.Commands;
using BizSeguridad.Domain;
using BizSeguridad.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Seguridad;

/// <summary>ABM de los grupos de usuarios y sus permisos. Solo orquesta: las reglas están en los casos de uso.</summary>
[Route("MIGASOFT/grupos")]
[ApiController]
public class GruposController(
    GetGrupoUseCase getGrupoUseCase,
    GetGruposUseCase getGruposUseCase,
    AddGrupoUseCase addGrupoUseCase,
    UpdateGrupoUseCase updateGrupoUseCase,
    DeleteGrupoUseCase deleteGrupoUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve un grupo con sus permisos y cuántos usuarios tiene.</summary>
    [HttpGet("{id:int}", Name = "GetGrupo")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getGrupoUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(GrupoPresenter.Present, "Grupo encontrado.");
    }

    /// <summary>Devuelve los grupos activos e inactivos, ordenados por nombre.</summary>
    [HttpGet(Name = "ListGrupos")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getGruposUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(GrupoPresenter.PresentResumenes, "Grupos.");
    }

    /// <summary>Da de alta un grupo con sus permisos.</summary>
    [HttpPost(Name = "AddGrupo")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Add([FromBody] AddGrupoRequest request, CancellationToken ct)
    {
        var resultado = await addGrupoUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetGrupo", g => new { id = g.Id }, GrupoPresenter.Present, "Grupo creado.");
    }

    /// <summary>
    /// Deja el grupo con el estado enviado: datos, activo y permisos (los que no vienen se quitan). No puede dejar al
    /// sistema sin administradores.
    /// </summary>
    [HttpPut("{id:int}", Name = "UpdateGrupo")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateGrupoRequest request, CancellationToken ct)
    {
        var resultado = await updateGrupoUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(GrupoPresenter.Present, "Grupo actualizado.");
    }

    /// <summary>Da de baja (lógica) un grupo. Solo si no tiene usuarios.</summary>
    /// <param name="id">Id del grupo.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteGrupo")]
    [RequierePermiso(CodigosPermiso.UsuariosAdministrar)]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteGrupoUseCase.ExecuteAsync(new BajaGrupoCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Grupo dado de baja.");
    }
}
