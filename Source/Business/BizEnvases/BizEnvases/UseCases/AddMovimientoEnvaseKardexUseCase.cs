using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;

namespace BizEnvases.UseCases
{
    public class AddMovimientoEnvaseKardexUseCase<TDTO>
    {
        private readonly IEnvaseKardexRepository _kardexRepository; 
        public AddMovimientoEnvaseKardexUseCase(IEnvaseKardexRepository kardexRepository)
        {
            _kardexRepository = kardexRepository;        
        }        

        public async Task<Result> ExecuteAsync(int userId, IEnumerable<EnvaseKardex> kardexMovs, CancellationToken ct)
            => await _kardexRepository.RegistrarMovimientoAsync(userId, kardexMovs, ct);
    }
}
