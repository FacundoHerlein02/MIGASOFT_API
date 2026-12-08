using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Articulos;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Articulos;
using BizArticulos.Commands;
using BizArticulos.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Articulos;

/// <summary>ABM de artículos con sus códigos de barras. Solo orquesta: las reglas están en los casos de uso.</summary>
[Route("MIGASOFT/articulos")]
[ApiController]
public class ArticulosController(
    GetArticuloUseCase getArticuloUseCase,
    BrowseArticulosUseCase browseArticulosUseCase,
    AddArticuloUseCase addArticuloUseCase,
    UpdateArticuloUseCase updateArticuloUseCase,
    DeleteArticuloUseCase deleteArticuloUseCase,
    SesionActual sesionActual) : ControllerBase
{
    /// <summary>Devuelve un artículo con sus códigos.</summary>
    /// <param name="id">Id del artículo.</param>
    [HttpGet("{id:int}", Name = "GetArticulo")]
    [RequierePermiso(CodigosPermiso.ArticulosVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await getArticuloUseCase.ExecuteAsync(id, ct);
        return resultado.ToActionResult(ArticuloPresenter.Present, "Artículo encontrado.");
    }

    /// <summary>Busca artículos (activos o no) por código, descripción o código de barras exacto.</summary>
    /// <param name="q">Texto a buscar. Para un código de barras, el código completo.</param>
    /// <param name="limite">Cantidad máxima de resultados (1 a 100).</param>
    [HttpGet("buscar", Name = "SearchArticulos")]
    [RequierePermiso(CodigosPermiso.ArticulosVer)]
    public async Task<ActionResult> Search([FromQuery] string? q, [FromQuery] int limite, CancellationToken ct)
    {
        var resultado = await browseArticulosUseCase.ExecuteAsync(new BusquedaArticulosCommand(q ?? string.Empty, limite), ct);
        return resultado.ToActionResult(ArticuloPresenter.PresentResumenes, "Artículos encontrados.");
    }

    /// <summary>Da de alta un artículo con sus códigos.</summary>
    [HttpPost(Name = "AddArticulo")]
    [RequierePermiso(CodigosPermiso.ArticulosAlta)]
    public async Task<ActionResult> Add([FromBody] AddArticuloRequest request, CancellationToken ct)
    {
        var resultado = await addArticuloUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetArticulo", a => new { id = a.Articulo.Id },
            ArticuloPresenter.Present, "Artículo creado.");
    }

    /// <summary>Modifica un artículo. Recibe el estado final: códigos con Id se modifican, sin Id se agregan y los que faltan se dan de baja.</summary>
    /// <param name="id">Id del artículo.</param>
    [HttpPut("{id:int}", Name = "UpdateArticulo")]
    [RequierePermiso(CodigosPermiso.ArticulosModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateArticuloRequest request, CancellationToken ct)
    {
        var resultado = await updateArticuloUseCase.ExecuteAsync(request.ToCommand(sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(ArticuloPresenter.Present, "Artículo actualizado.");
    }

    /// <summary>Da de baja (lógica) un artículo y sus códigos. No se puede si tiene stock en alguna sucursal.</summary>
    /// <param name="id">Id del artículo.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteArticulo")]
    [RequierePermiso(CodigosPermiso.ArticulosBaja)]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await deleteArticuloUseCase.ExecuteAsync(new BajaArticuloCommand(sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Artículo dado de baja.");
    }
}
