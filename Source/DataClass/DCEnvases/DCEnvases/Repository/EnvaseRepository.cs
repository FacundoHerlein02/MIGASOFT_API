using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Entities;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;
using Models= DCCore.Persistence.Generated.Entities;
namespace DCEnvases.Repository;

public class EnvaseRepository : IReadOnlyRepository<Envase, int>, IGenericRepository<Envase>, IGenericBrowseRepository<Envase>
{
    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private DateTime AhoraUtc => _timeProvider.GetUtcNow().UtcDateTime;
    public EnvaseRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<Envase>> AddAsync(Envase envase,CancellationToken ct)
    {           
        var envaseModel = new Models.Envase()
        {
            Id = envase.Id,
            Codigo = envase.Codigo,
            Descripcion = envase.Descripcion,
            CreateUserId = 1,
            CreatedDateUtc = AhoraUtc,
            UpdatedUserId = 1,
            UpdatedDateUtc= AhoraUtc
        };

        await _dbContext.Envase.AddAsync(envaseModel, ct);
        await _dbContext.SaveChangesAsync(ct);

        envase.Id = envaseModel.Id;
        envase.RowVersion = envaseModel.RowVersion;  // EF la relee después del INSERT
        return Result<Envase>.Success(envase);
    }

    public async Task<Result<Envase>> UpdateAsync(Envase envase, CancellationToken ct)
    {
        //Busca el envase a actualizar
        var envaseModel = await _dbContext.Envase.FindAsync(envase.Id, ct);

        if (envaseModel == null)
            return Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(envase.Id));

        if (envase.RowVersion.Length == 0)
            return Result<Envase>.Failure(Errors.Generales.VersionRequerida);

        // La fila se leyó recién: hay que decirle a EF que compare contra la versión que vio la UI,
        // así el UPDATE sale con "WHERE RowVersion = @versionDeLaUI".
        _dbContext.Entry(envaseModel).Property(e => e.RowVersion).OriginalValue = envase.RowVersion;

        envaseModel.Codigo=envase.Codigo;
        envaseModel.Descripcion=envase.Descripcion;
        envaseModel.UpdatedUserId = 1;
        envaseModel.UpdatedDateUtc= AhoraUtc;

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 0 filas afectadas: otro usuario lo modificó (o borró) después de que la UI lo leyó.
            return Result<Envase>.Failure(Errors.Generales.RegistroModificado);
        }

        envase.RowVersion = envaseModel.RowVersion;  // versión nueva, para que la UI pueda volver a editar
        return Result<Envase>.Success(envase);
    }

    public async Task<IEnumerable<Envase>> GetAllAsync(CancellationToken ct)
    {
        return await _dbContext.Envase
            .Select(e => new Envase
            {
                Id = e.Id,
                Codigo = e.Codigo,
                Descripcion = e.Descripcion,
                RowVersion = e.RowVersion

            }).ToListAsync(ct); 
    }   

    public async Task<Result<Envase>> GetByIdAsync(int id, CancellationToken ct)
    {
        var envase = await _dbContext.Envase
            .Where(e => e.Id == id)
            .Select(e => new Envase { Id = e.Id, Codigo = e.Codigo, Descripcion = e.Descripcion, RowVersion = e.RowVersion })
            .FirstOrDefaultAsync(ct);

        return envase is null
            ? Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(id))
            : Result<Envase>.Success(envase);
    }

    //Busqueda de envases por campos
    public async Task<IEnumerable<Envase>> BrowseAsync(string text, int limit,CancellationToken ct)
    {
        return await _dbContext.Envase.Where(e => e.Codigo.Contains(text) || e.Descripcion.Contains(text))
                                                .OrderBy(e => e.Codigo)
                                                .Take(limit)
                                                .Select(e => new Envase
                                                {
                                                    Id = e.Id,
                                                    Codigo = e.Codigo,
                                                    Descripcion = e.Descripcion,
                                                    RowVersion = e.RowVersion
                                                }).ToListAsync(ct);
    }        
}
