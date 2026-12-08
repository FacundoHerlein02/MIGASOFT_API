using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Presenters.Envases;
using ApiWeb.Responses;
using BizCore.Interfaces;
using BizEnvases.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases;

/// <summary>Tipos de movimiento de kardex y si suman o restan stock.</summary>
[Route("MIGASOFT/envases/tipos-movimiento")]
[ApiController]
[Authorize]
public class EnvaseKardexTipoMovController : ControllerBase
{
    private readonly IReadOnlyRepository<EnvaseKardexTipoMov, string> _readOnlyRepository;

    public EnvaseKardexTipoMovController(IReadOnlyRepository<EnvaseKardexTipoMov, string> readOnlyRepository)
    {
        _readOnlyRepository = readOnlyRepository;
    }

    /// <summary>Devuelve un tipo de movimiento vigente.</summary>
    /// <param name="codigo">Código del tipo de movimiento.</param>
    [HttpGet("{codigo}", Name = "GetTipoMovimientoEnvase")]
    public async Task<ActionResult> Get([FromRoute] string codigo, CancellationToken ct)
    {
        var resultado = await _readOnlyRepository.GetByIdAsync(codigo, ct);
        return resultado.ToActionResult(EnvasePresenter.PresentTipo, "Tipo de movimiento encontrado.");
    }

    /// <summary>Devuelve todos los tipos de movimiento vigentes.</summary>
    [HttpGet(Name = "ListTiposMovimientoEnvase")]
    public async Task<ActionResult> List(CancellationToken ct)
    {
        var tipos = await _readOnlyRepository.GetAllAsync(ct);

        return Ok(new ApiResponse<IReadOnlyList<TipoMovimientoKardexDTO>>
        {
            IsSuccess = true,
            Data = EnvasePresenter.PresentTipos(tipos),
            Message = "Tipos de movimientos encontrados."
        });
    }
}
