using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Catalogos;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Catalogos;
using BizCatalogos.Commands;
using BizCatalogos.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Catalogos;

/// <summary>ABM de sucursales. Consultarlas pide solo el token: llenan los combos de stock y de envases.</summary>
[Route("MIGASOFT/sucursales")]
[ApiController]
public class SucursalesController(
    GetSucursalUseCase getSucursalUseCase,
    GetSucursalesUseCase getSucursalesUseCase,
    AddSucursalUseCase addSucursalUseCase,
    UpdateSucursalUseCase updateSucursalUseCase,
    DeleteSucursalUseCase deleteSucursalUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve una sucursal vigente.</summary>
    /// <param name="id">Id de la sucursal.</param>
    [HttpGet("{id:int}", Name = "GetSucursal")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getSucursalUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentSucursal, "Sucursal encontrada.");
    }

    /// <summary>Devuelve las sucursales vigentes, ordenadas por código.</summary>
    [HttpGet(Name = "ListSucursales")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var resultado = await getSucursalesUseCase.ExecuteAsync(ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentSucursales, "Sucursales encontradas.");
    }

    /// <summary>
    /// Da de alta una sucursal. Código y descripción no se repiten entre las vigentes; el prefijo no se repite nunca.
    /// </summary>
    [HttpPost(Name = "AddSucursal")]
    [RequierePermiso(CodigosPermiso.SucursalesAlta)]
    public async Task<ActionResult> Add([FromBody] AddSucursalRequest request, CancellationToken ct)
    {
        var resultado = await addSucursalUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetSucursal", s => new { id = s.Id }, CatalogosPresenter.PresentSucursal, "Sucursal creada.");
    }

    /// <summary>Modifica una sucursal. El prefijo solo se puede cambiar si todavía no emitió ningún documento.</summary>
    /// <param name="id">Id de la sucursal.</param>
    [HttpPut("{id:int}", Name = "UpdateSucursal")]
    [RequierePermiso(CodigosPermiso.SucursalesModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateSucursalRequest request, CancellationToken ct)
    {
        var resultado = await updateSucursalUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentSucursal, "Sucursal actualizada.");
    }

    /// <summary>Da de baja (lógica) una sucursal. No se puede si tiene stock de artículos o de envases.</summary>
    /// <param name="id">Id de la sucursal.</param>
    /// <param name="rowVersion">El rowVersion que vino en el GET, codificado para URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteSucursal")]
    [RequierePermiso(CodigosPermiso.SucursalesBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteSucursalUseCase.ExecuteAsync(
            new BajaSucursalCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Sucursal dada de baja.");
    }
}
