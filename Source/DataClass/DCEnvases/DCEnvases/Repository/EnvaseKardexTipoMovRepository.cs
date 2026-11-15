using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
namespace DCEnvases.Repository
{
    public class EnvaseKardexTipoMovRepository : IReadOnlyRepository<EnvaseKardexTipoMov,string>
    {
        private readonly AppDbContext _dbContext;
        public EnvaseKardexTipoMovRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<EnvaseKardexTipoMov>> GetAllAsync(CancellationToken ct)
        {
            var response=
                await _dbContext.EnvaseKardexTipoMov.Select(e => new EnvaseKardexTipoMov
                {
                    Id = e.Id,
                    Descripcion = e.Descripcion,
                    Impacto = e.Impacto
                }).ToListAsync(ct);
            
            return response;
        }
            

        public async Task<Result<EnvaseKardexTipoMov>> GetByIdAsync(string id,CancellationToken ct)
        {
            var tipoMovModel = await _dbContext.EnvaseKardexTipoMov.FindAsync(id, ct);

            if (tipoMovModel == null)
                return Result<EnvaseKardexTipoMov>.Failure(Errors.Envases.TipoMovimientoNoEncontrado(id));                

            return Result<EnvaseKardexTipoMov>.Success(new EnvaseKardexTipoMov
            {
                Id = tipoMovModel.Id,
                Descripcion = tipoMovModel.Descripcion,
                Impacto= tipoMovModel.Impacto
            });           
        }
    }
}
