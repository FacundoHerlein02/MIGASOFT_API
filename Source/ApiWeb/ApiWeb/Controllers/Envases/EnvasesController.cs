using ApiWeb.Autenticacion;
using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Commands;
using BizEnvases.Entities;
using BizEnvases.UseCases;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases;

/// <summary>ABM de envases y consulta de su stock por sucursal.</summary>
[Route("MIGASOFT/envases")]
[ApiController]
public class EnvasesController : ControllerBase
{
    private readonly IReadOnlyRepository<Envase, int> _readRepository;
    private readonly IGenericBrowseRepository<Envase> _browseRepository;
    private readonly AddEnvaseUseCase _addUseCase;
    private readonly UpdateEnvaseUseCase _updateUseCase;
    private readonly DeleteEnvaseUseCase _deleteUseCase;
    private readonly GetStockEnvasesUseCase<EnvaseStockDTO> _getStockUseCase;
    private readonly SesionActual _sesionActual;

    public EnvasesController(IReadOnlyRepository<Envase, int> readRepository
      , IGenericBrowseRepository<Envase> browseRepository
      , AddEnvaseUseCase addUseCase
      , UpdateEnvaseUseCase updateUseCase
      , DeleteEnvaseUseCase deleteUseCase
      , GetStockEnvasesUseCase<EnvaseStockDTO> getStockUseCase
      , SesionActual sesionActual)
    {
        _readRepository = readRepository;
        _browseRepository = browseRepository;
        _addUseCase = addUseCase;
        _updateUseCase = updateUseCase;
        _deleteUseCase = deleteUseCase;
        _getStockUseCase = getStockUseCase;
        _sesionActual = sesionActual;
    }

    /// <summary>Devuelve un envase vigente.</summary>
    /// <param name="id">Id del envase.</param>
    [HttpGet("{id:int}", Name = "GetEnvase")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> Get([FromRoute] int id, CancellationToken ct)
    {
        var resultado = await _readRepository.GetByIdAsync(id, ct);
        return resultado.ToActionResult(EnvasePresenter.Present, "Envase encontrado con éxito.");
    }

    /// <summary>Devuelve todos los envases vigentes.</summary>
    [HttpGet(Name = "ListEnvases")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var envases = await _readRepository.GetAllAsync(ct);

        return Ok(new ApiResponse<IReadOnlyList<EnvaseDTO>>
        {
            IsSuccess = true,
            Message = "Envases encontrados con éxito.",
            Data = EnvasePresenter.PresentLista(envases)
        });
    }

    /// <summary>Busca envases vigentes por código o descripción.</summary>
    /// <param name="q">Texto a buscar, de 2 caracteres o más.</param>
    /// <param name="limite">Cantidad máxima de resultados (mayor a 0).</param>
    [HttpGet("buscar", Name = "SearchEnvases")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> Search([FromQuery] string q, [FromQuery] int limite, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2 || limite <= 0)
            return BadRequest(new ApiResponse<object>
            {
                IsSuccess = false,
                Message = "Error al realizar la búsqueda",
                Errors = [Errors.Generales.ParametrosInvalidos.ToApiError()]
            });

        var envases = await _browseRepository.BrowseAsync(q, limite, ct);

        return Ok(new ApiResponse<IReadOnlyList<EnvaseDTO>>
        {
            IsSuccess = true,
            Data = EnvasePresenter.PresentLista(envases),
            Message = "Éxito al realizar la búsqueda"
        });
    }

    /// <summary>Devuelve el stock de envases por sucursal.</summary>
    /// <param name="envaseId">Opcional: solo el stock de ese envase. Sin él, el de todos.</param>
    [HttpGet("stock", Name = "ListStockEnvases")]
    [RequierePermiso(CodigosPermiso.EnvasesVer)]
    public async Task<ActionResult> ListStock([FromQuery] int? envaseId, CancellationToken ct)
    {
        var response = await _getStockUseCase.ExecuteAsync(envaseId ?? 0, ct);

        return Ok(new ApiResponse<IEnumerable<EnvaseStockDTO>>
        {
            IsSuccess = true,
            Data = response,
            Message = "Éxito al realizar la búsqueda"
        });
    }

    /// <summary>Da de alta un envase. El código no se puede repetir entre envases vigentes.</summary>
    [HttpPost(Name = "AddEnvase")]
    [RequierePermiso(CodigosPermiso.EnvasesAlta)]
    public async Task<ActionResult> Add([FromBody] AddEnvaseRequest request, CancellationToken ct)
    {
        var resultado = await _addUseCase.ExecuteAsync(request.ToCommand(_sesionActual.UsuarioId), ct);
        return resultado.ToCreatedResult("GetEnvase", e => new { id = e.Id }, EnvasePresenter.Present, "Envase creado con éxito");
    }

    /// <summary>Modifica el código y la descripción de un envase.</summary>
    /// <param name="id">Id del envase.</param>
    [HttpPut("{id:int}", Name = "UpdateEnvase")]
    [RequierePermiso(CodigosPermiso.EnvasesModificar)]
    public async Task<ActionResult> Update([FromRoute] int id, [FromBody] UpdateEnvaseRequest request, CancellationToken ct)
    {
        var resultado = await _updateUseCase.ExecuteAsync(request.ToCommand(_sesionActual.UsuarioId, id), ct);
        return resultado.ToActionResult(EnvasePresenter.Present, "Envase actualizado con éxito.");
    }

    /// <summary>Da de baja (lógica) un envase. No se puede si tiene stock o si algún cliente lo adeuda.</summary>
    /// <param name="id">Id del envase.</param>
    /// <param name="rowVersion">Versión que vino en el GET, en base64 y codificada para la URL.</param>
    [HttpDelete("{id:int}", Name = "DeleteEnvase")]
    [RequierePermiso(CodigosPermiso.EnvasesBaja)]
    public async Task<ActionResult> Delete(
        [FromRoute] int id, [FromQuery] byte[]? rowVersion, CancellationToken ct)
    {
        var resultado = await _deleteUseCase.ExecuteAsync(new BajaEnvaseCommand(_sesionActual.UsuarioId, id, rowVersion ?? []), ct);
        return resultado.ToActionResult("Envase dado de baja.");
    }
}
