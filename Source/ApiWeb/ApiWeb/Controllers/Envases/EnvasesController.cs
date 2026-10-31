using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using BizEnvases.UseCases;
using DCEnvases.DTO;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Controllers.Envases
{
    [Route("MIGASOFT/[controller]")]
    [ApiController]
    public class EnvasesController : ControllerBase
    {
        private readonly IRepository<Envase> _repositoryEnvase;
        private readonly IEnvaseBrowseRepository<Envase> _respositoryBrowse;   
        private readonly IEnvaseStockRepository _envaseStockRepository;
        private readonly IEnvasesPresenter<EnvaseStockQueryResult, EnvaseStockDTO> _presenter;
        public EnvasesController(IRepository<Envase> repository
            , IEnvaseBrowseRepository<Envase> respositoryBrowse            
            , IEnvaseStockRepository envaseStockRepository
            , IEnvasesPresenter<EnvaseStockQueryResult, EnvaseStockDTO> presenter)
        {
            _repositoryEnvase = repository;
            _respositoryBrowse = respositoryBrowse;           
            _envaseStockRepository = envaseStockRepository;
            _presenter = presenter;
        }

        [HttpGet("getEnvase/{id}", Name = "GetEnvaseByidAsync")]
        public async Task<ActionResult> GetEnvaseByidAsync(int id, CancellationToken ct)
        {
            var resultado = await _repositoryEnvase.GetByIdAsync(id, ct);
            return resultado.ToActionResult("Envase encontrado con éxito.");
        }       

        [HttpGet("getAllEnvases", Name = "GetAllEnvasesAsync")]
        public async Task<ActionResult> GetAllEnvasesAsync(CancellationToken ct)
        {            
            var envases = await _repositoryEnvase.GetAllAsync(ct);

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
          
            await _repositoryEnvase.AddAsync(envase,ct);

            return CreatedAtRoute(
                "GetEnvaseByidAsync",
                new { id = envase.Id },
                new ApiResponse<Envase>
                {
                    IsSuccess=true,
                    Message="Envase creado con éxito",
                    Data= envase
                });
        }     

        [HttpPut("updateEnvase/{id}",Name = "UpdateEnvaseAsync")]
        public async Task<ActionResult> UpdateEnvaseAsync(int id, Envase envase, CancellationToken ct)
        {
            envase.Id = id;
            var resultado = await _repositoryEnvase.UpdateAsync(envase, ct);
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

            var response = await _respositoryBrowse.BrowseAsync(q,l,ct);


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
            var useCase = new GetStockEnvasesUseCase<EnvaseStockDTO>(_envaseStockRepository, _presenter);
            var response = await useCase.ExecuteAsync(id,ct);

            return Ok(new ApiResponse<IEnumerable<EnvaseStockDTO>>
            {
                IsSuccess = true,
                Data = response,
                Message = "Éxito al realizar la búsqueda"
            });
        }
    }
}
