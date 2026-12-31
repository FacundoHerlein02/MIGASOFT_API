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

/// <summary>ABM de localidades. Consultarlas pide solo el token: llenan el combo de las direcciones.</summary>
[Route("MIGASOFT/localidades")]
[ApiController]
public class LocalidadesController(
    GetLocalidadUseCase getLocalidadUseCase,
    GetLocalidadesProvinciaUseCase getLocalidadesProvinciaUseCase,
    AddLocalidadUseCase addLocalidadUseCase,
    UpdateLocalidadUseCase updateLocalidadUseCase,
    DeleteLocalidadUseCase deleteLocalidadUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve una localidad, activa o no.</summary>
    /// <param name="id">Id de la localidad.</param>
    [HttpGet("{id:int}", Name = "GetLocalidad")]
    [Authorize]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getLocalidadUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentLocalidad, "Localidad encontrada.");
    }

    /// <summary>Devuelve las localidades de una provincia, ordenadas por nombre.</summary>
    /// <param name="provinciaId">Id de la provincia.</param>
    /// <param name="incluirInactivas">true para traer también las inactivas (para administrarlas). false por defecto.</param>
    [HttpGet("/MIGASOFT/provincias/{provinciaId:int}/localidades", Name = "ListLocalidadesProvincia")]
    [Authorize]
    public async Task<ActionResult> ListPorProvincia(
        [FromRoute] int provinciaId, CancellationToken ct, [FromQuery] bool incluirInactivas = false)
    {
        var resultado = await getLocalidadesProvinciaUseCase.ExecuteAsync(provinciaId, incluirInactivas, ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentLocalidades, "Localidades encontradas.");
    }

    /// <summary>Da de alta una localidad. El nombre no se repite en la provincia, sin distinguir tildes ni mayúsculas.</summary>
    [HttpPost(Name = "AddLocalidad")]
    [RequierePermiso(CodigosPermiso.CatalogosAlta)]
    public async Task<ActionResult> Add([FromBody] AddLocalidadRequest request, CancellationToken ct)
    {
        var resultado = await addLocalidadUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetLocalidad", l => new { id = l.Id }, CatalogosPresenter.PresentLocalidad, "Localidad creada.");
    }

    /// <summary>Modifica el nombre de una localidad y si está activa. La provincia no cambia.</summary>
    /// <param name="id">Id de la localidad.</param>
    [HttpPut("{id:int}", Name = "UpdateLocalidad")]
    [RequierePermiso(CodigosPermiso.CatalogosModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateLocalidadRequest request, CancellationToken ct)
    {
        var resultado = await updateLocalidadUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(CatalogosPresenter.PresentLocalidad, "Localidad actualizada.");
    }

    /// <summary>Da de baja (lógica) una localidad. No se puede si la usa algún cliente: en ese caso, desactivarla.</summary>
    /// <param name="id">Id de la localidad.</param>
    /// <param name="rowVersion">El rowVersion que vino en el GET, codificado para URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteLocalidad")]
    [RequierePermiso(CodigosPermiso.CatalogosBaja)]
    public async Task<ActionResult> Delete([FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteLocalidadUseCase.ExecuteAsync(
            new BajaLocalidadCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Localidad dada de baja.");
    }
}
