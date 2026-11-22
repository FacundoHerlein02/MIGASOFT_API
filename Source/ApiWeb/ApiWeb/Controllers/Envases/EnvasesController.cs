using ApiWeb.Contracts.Envases;
using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases;

[Route("MIGASOFT/[controller]")]
[ApiController]
public class EnvasesController : ControllerBase
{
    private readonly IReadOnlyRepository<Envase, int> _readRepository;
    private readonly IGenericRepository<Envase> _writeRepository;
    private readonly IGenericBrowseRepository<Envase> _browseRepository;
    private readonly GetStockEnvasesUseCase<EnvaseStockDTO> _getStockUseCase;

    public EnvasesController(IReadOnlyRepository<Envase, int> readRepository
      , IGenericRepository<Envase> writeRepository
      , IGenericBrowseRepository<Envase> browseRepository
      , GetStockEnvasesUseCase<EnvaseStockDTO> getStockUseCase)
    {
        _readRepository = readRepository;
        _writeRepository = writeRepository;
        _browseRepository = browseRepository;
        _getStockUseCase = getStockUseCase;
    }  

    [HttpGet("getEnvase/{id}", Name = "GetEnvaseByidAsync")]
    public async Task<ActionResult> GetEnvaseByidAsync(int id, CancellationToken ct)
    {
        var resultado = await _readRepository.GetByIdAsync(id, ct);
        return resultado.ToActionResult("Envase encontrado con éxito.");
    }

    [HttpGet("getAllEnvases", Name = "GetAllEnvasesAsync")]
    public async Task<ActionResult> GetAllEnvasesAsync(CancellationToken ct)
    {
        var envases = await _readRepository.GetAllAsync(ct);

        //Devuelve la lista
        return Ok(new ApiResponse<IEnumerable<Envase>>
        {
            IsSuccess = true,
            Message = "Envases encontrados con éxito.",
            Data = envases
        });
    }

    [HttpPost("addEnvase",Name = "AddEnvaseAsync")]
    public async Task<ActionResult> AddEnvaseAsync(Envase envase, CancellationToken ct)
    {     
      
        var resultado = await _writeRepository.AddAsync(envase, ct);
        if (!resultado.IsSuccess)
            return resultado.ToActionResult();

        return CreatedAtRoute(
            "GetEnvaseByidAsync",
            new { id = resultado.Value!.Id },
            new ApiResponse<Envase>
            {
                IsSuccess=true,
                Message="Envase creado con éxito",
                Data= resultado.Value
            });
    }     

    [HttpPut("updateEnvase/{id}",Name = "UpdateEnvaseAsync")]
    public async Task<ActionResult> UpdateEnvaseAsync(int id, Envase envase, CancellationToken ct)
    {
        envase.Id = id;
        var resultado = await _writeRepository.UpdateAsync(envase, ct);
        return resultado.ToActionResult("Envase actualizado con éxito.");
    }       

    [HttpGet("browseEnvases", Name = "BrowseByFiledsEnvases")]
    public async Task<ActionResult> BrowseByFiledsEnvases([FromQuery] string q, [FromQuery] int l, CancellationToken ct)
    {
        if (q == null || String.IsNullOrWhiteSpace(q) || q.Length < 2 || l <= 0)
            return BadRequest(new ApiResponse<object>
            {
                IsSuccess = false,
                Message = "Error al realizar la búsqueda",
                Errors = [Errors.Generales.ParametrosInvalidos.ToApiError()]
            });

        var response = await _browseRepository.BrowseAsync(q,l,ct);


        return Ok(new ApiResponse<IEnumerable<Envase>>
        { 
            IsSuccess=true,
            Data=response,
            Message="Éxito al realizar la búsqueda"
        });            
    }

    [HttpGet("getStockEnvases/{id}", Name = "GetStockEnvases")]
    public async Task<ActionResult> GetStockEnvases(int id, CancellationToken ct)
    {        
        var response = await _getStockUseCase.ExecuteAsync(id, ct);

        return Ok(new ApiResponse<IEnumerable<EnvaseStockDTO>>
        {
            IsSuccess = true,
            Data = response,
            Message = "Éxito al realizar la búsqueda"
        });
    }
}
