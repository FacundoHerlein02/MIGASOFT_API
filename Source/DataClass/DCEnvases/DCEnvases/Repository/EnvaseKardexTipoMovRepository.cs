using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using DCCore;
using Microsoft.EntityFrameworkCore;
namespace DCEnvases.Repository
{
    public class EnvaseKardexTipoMovRepository : IReadOnlyRepository<EnvaseKardexTipoMov,char>
    {
        private readonly AppDbContext _dbContext;
        public EnvaseKardexTipoMovRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<EnvaseKardexTipoMov>> GetAllAsync(CancellationToken ct)
        {
            var response=
                await _dbContext.EnvasesKardexTiposMovs.Select(e => new EnvaseKardexTipoMov
                {
                    Id = e.Id,
                    Descripcion = e.Descripcion,
                    Impacto = e.Impacto
                }).ToListAsync(ct);
            
            return response;
        }
            

        public async Task<Result<EnvaseKardexTipoMov>> GetByIdAsync(char id,CancellationToken ct)
        {
            var tipoMovModel = await _dbContext.EnvasesKardexTiposMovs.FindAsync(id, ct);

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
