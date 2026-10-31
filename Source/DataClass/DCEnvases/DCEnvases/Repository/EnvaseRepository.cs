using BizEnvases.Entities;
using BizEnvases.Interfaces;
using DCCore;
using Microsoft.EntityFrameworkCore;
using DCCore.Models;
using BizCore.Results;
namespace DCEnvases.Repository
{
    public class EnvaseRepository :IRepository<Envase>, IEnvaseBrowseRepository<Envase>
    {
        private readonly AppDbContext _dbContext;
        private readonly TimeProvider _timeProvider;
        private DateTime AhoraUtc => _timeProvider.GetUtcNow().UtcDateTime;
        public EnvaseRepository(AppDbContext dbContext, TimeProvider timeProvider)
        {
            _dbContext = dbContext;
            _timeProvider = timeProvider;
        }

        public async Task AddAsync(Envase envase,CancellationToken ct)
        {           
            var envaseModel = new EnvaseModel()
            {
                Id = envase.Id,
                Codigo = envase.Codigo,
                Descripcion = envase.Descripcion,
                CreateUserId = 1,
                CreatedDateUtc = AhoraUtc,
                UpdatedUserId = 1,
                UpdatedDateUtc= AhoraUtc
            };

            await _dbContext.Envases.AddAsync(envaseModel, ct);
            await _dbContext.SaveChangesAsync(ct);

            envase.Id = envaseModel.Id;
        }

        public async Task<Result> UpdateAsync(Envase envase, CancellationToken ct)
        {
            //Busca el envase a actualizar
            var envaseModel = await _dbContext.Envases.FindAsync(envase.Id, ct);

            if (envaseModel == null)
                return Result.Failure(Errors.Envases.EnvaseNoEncontrado(envase.Id));           

            envaseModel.Codigo=envase.Codigo;
            envaseModel.Descripcion=envase.Descripcion;
            envaseModel.UpdatedUserId = 1;
            envaseModel.UpdatedDateUtc= AhoraUtc;

            await _dbContext.SaveChangesAsync(ct);
            return Result.Success();
        }

        public async Task<IEnumerable<Envase>> GetAllAsync(CancellationToken ct)
        { 
            var response=
                await _dbContext.Envases
                .Select(e => new Envase
                {
                    Id = e.Id,
                    Codigo = e.Codigo,
                    Descripcion = e.Descripcion

                }).ToListAsync(ct);          

            return response;
        }     

        public async Task<Result<Envase>> GetByIdAsync(int id, CancellationToken ct)
        {
            var envaseModel = await _dbContext.Envases.FindAsync(id, ct);

            if (envaseModel == null)
                return Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(id));

            return Result<Envase>.Success(new Envase
            {
                Id = envaseModel.Id,
                Codigo = envaseModel.Codigo,
                Descripcion = envaseModel.Descripcion
            });               
        }

        //Busqueda de envases por campos
        public async Task<IEnumerable<Envase>> BrowseAsync(string text, int limit,CancellationToken ct)
        {
            var response=await _dbContext.Envases.Where(e => e.Codigo.Contains(text) || e.Descripcion.Contains(text))
                                                    .OrderBy(e => e.Codigo)
                                                    .Take(limit)
                                                    .Select(e => new Envase
                                                    {
                                                        Id = e.Id,
                                                        Codigo = e.Codigo,
                                                        Descripcion = e.Descripcion
                                                    }).ToListAsync(ct);           

            return response;
        }        
    }
}
