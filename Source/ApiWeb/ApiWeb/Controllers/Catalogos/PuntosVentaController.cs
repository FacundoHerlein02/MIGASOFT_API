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

/// <summary>ABM de puntos de venta, con los permisos de las sucursales. Consultarlos pide solo el token.</summary>
[Route("MIGASOFT/puntos-venta")]
[ApiController]
public class PuntosVentaController(
    GetPuntoVentaUseCase getPuntoVentaUseCase,
    GetPuntosVentaUseCase getPuntosVentaUseCase,
    AddPuntoVentaUseCase addPuntoVentaUseCase,
    UpdatePuntoVentaUseCase updatePuntoVentaUseCase,
    DeletePuntoVentaUseCase deletePuntoVentaUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve un punto de venta, activo o no.</summary>
    /// <param name="id">Id del punto de venta (no es su número).</param>
    [HttpGet("{id:int}", Name = "GetPuntoVenta")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getPuntoVentaUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentPuntoVenta, "Punto de venta encontrado.");
    }

    /// <summary>Devuelve los puntos de venta, ordenados por número.</summary>
    /// <param name="incluirInactivos">true para traer también los inactivos (para administrarlos). false por defecto.</param>
    [HttpGet(Name = "ListPuntosVenta")]
    [Authorize]
    public async Task<ActionResult> List(CancellationToken ct, [FromQuery] bool incluirInactivos = false)
    {
        var resultado = await getPuntosVentaUseCase.ExecuteAsync(incluirInactivos, ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentPuntosVenta, "Puntos de venta encontrados.");
    }

    /// <summary>Da de alta un punto de venta con el número que tiene en ARCA, que no se repite nunca.</summary>
    [HttpPost(Name = "AddPuntoVenta")]
    [RequierePermiso(CodigosPermiso.SucursalesAlta)]
    public async Task<ActionResult> Add([FromBody] AddPuntoVentaRequest request, CancellationToken ct)
    {
        var resultado = await addPuntoVentaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult(
            "GetPuntoVenta", p => new { id = p.Id }, CatalogosPresenter.PresentPuntoVenta, "Punto de venta creado.");
    }

    /// <summary>Modifica un punto de venta. El número solo se puede cambiar si todavía no numeró ningún comprobante.</summary>
    /// <param name="id">Id del punto de venta (no es su número).</param>
    [HttpPut("{id:int}", Name = "UpdatePuntoVenta")]
    [RequierePermiso(CodigosPermiso.SucursalesModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdatePuntoVentaRequest request, CancellationToken ct)
    {
        var resultado = await updatePuntoVentaUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentPuntoVenta, "Punto de venta actualizado.");
    }

    /// <summary>Da de baja (lógica) un punto de venta. No se puede si lo usa alguna sucursal.</summary>
    /// <param name="id">Id del punto de venta (no es su número).</param>
    /// <param name="rowVersion">El rowVersion que vino en el GET, codificado para URL.</param>
    [HttpDelete("{id:int}", Name = "DeletePuntoVenta")]
    [RequierePermiso(CodigosPermiso.SucursalesBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deletePuntoVentaUseCase.ExecuteAsync(
            new BajaPuntoVentaCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Punto de venta dado de baja.");
    }
}
