using BizCore.Interfaces;
using BizCore.Results;
using BizEnvases.Entities;
using BizEnvases.Interfaces;
using DCCore.Persistence.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Models = DCCore.Persistence.Generated.Entities;

namespace DCEnvases.Repository;

/// <summary>ABM y lecturas de envases. Un envase dado de baja no se lee ni se modifica.</summary>
public class EnvaseRepository : IReadOnlyRepository<Envase, int>, IGenericRepository<Envase>, IGenericBrowseRepository<Envase>,
    IEnvaseRepository
{
    private const int SqlClaveDuplicada = 2601;
    private const int SqlRestriccionUnicaViolada = 2627;
    private const string IndiceUnicoCodigo = "UX_Envase_Codigo";


    private readonly AppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private DateTime AhoraUtc => _timeProvider.GetUtcNow().UtcDateTime;

    public EnvaseRepository(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<Envase>> AddAsync(Envase envase, CancellationToken ct)
    {
        var envaseModel = new Models.Envase()
        {
            Codigo = envase.Codigo,
            Descripcion = envase.Descripcion,
            CreateUserId = envase.CreateUserId,
            CreatedDateUtc = AhoraUtc,
            UpdatedUserId = envase.CreateUserId,
            UpdatedDateUtc = AhoraUtc
        };

        await _dbContext.Envase.AddAsync(envaseModel, ct);
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsCodigoDuplicado(ex))
        {
            // Otra alta con el mismo código ganó la carrera. La fila fallida no debe quedar pendiente en el contexto.
            _dbContext.Entry(envaseModel).State = EntityState.Detached;
            return Result<Envase>.Failure(Errors.Envases.CodigoDuplicado);
        }

        envase.Id = envaseModel.Id;
        envase.RowVersion = envaseModel.RowVersion;  // EF la relee después del INSERT
        return Result<Envase>.Success(envase);
    }

    public async Task<Result<Envase>> UpdateAsync(Envase envase, CancellationToken ct)
    {
        if (envase.RowVersion.Length == 0)
            return Result<Envase>.Failure(Errors.Generales.VersionRequerida);

        var envaseModel = await _dbContext.Envase
            .FirstOrDefaultAsync(e => e.Id == envase.Id && !e.IsDeleted, ct);

        if (envaseModel == null)
            return Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(envase.Id));

        // La fila se leyó recién: hay que decirle a EF que compare contra la versión que vio la UI,
        // así el UPDATE sale con "WHERE RowVersion = @versionDeLaUI".
        _dbContext.Entry(envaseModel).Property(e => e.RowVersion).OriginalValue = envase.RowVersion;

        envaseModel.Codigo = envase.Codigo;
        envaseModel.Descripcion = envase.Descripcion;
        envaseModel.UpdatedUserId = envase.UpdatedUserId;
        envaseModel.UpdatedDateUtc = AhoraUtc;

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 0 filas afectadas: otro usuario lo modificó (o borró) después de que la UI lo leyó.
            return Result<Envase>.Failure(Errors.Generales.RegistroModificado);
        }
        catch (DbUpdateException ex) when (EsCodigoDuplicado(ex))
        {
            return Result<Envase>.Failure(Errors.Envases.CodigoDuplicado);
        }

        envase.RowVersion = envaseModel.RowVersion;  // versión nueva, para que la UI pueda volver a editar
        return Result<Envase>.Success(envase);
    }

    public async Task<IEnumerable<Envase>> GetAllAsync(CancellationToken ct)
    {
        return await _dbContext.Envase
            .Where(e => !e.IsDeleted)
            .OrderBy(e => e.Codigo)
            .Select(e => new Envase { Id = e.Id, Codigo = e.Codigo, Descripcion = e.Descripcion, RowVersion = e.RowVersion })
            .ToListAsync(ct);
    }

    public async Task<Result<Envase>> GetByIdAsync(int id, CancellationToken ct)
    {
        var envase = await _dbContext.Envase
            .Where(e => e.Id == id && !e.IsDeleted)
            .Select(e => new Envase { Id = e.Id, Codigo = e.Codigo, Descripcion = e.Descripcion, RowVersion = e.RowVersion })
            .FirstOrDefaultAsync(ct);

        return envase is null
            ? Result<Envase>.Failure(Errors.Envases.EnvaseNoEncontrado(id))
            : Result<Envase>.Success(envase);
    }

    /// <summary>Busca envases vigentes cuyo código o descripción contengan el texto.</summary>
    public async Task<IEnumerable<Envase>> BrowseAsync(string text, int limit, CancellationToken ct)
    {
        return await _dbContext.Envase
            .Where(e => !e.IsDeleted && (e.Codigo.Contains(text) || e.Descripcion.Contains(text)))
            .OrderBy(e => e.Codigo)
            .Take(limit)
            .Select(e => new Envase { Id = e.Id, Codigo = e.Codigo, Descripcion = e.Descripcion, RowVersion = e.RowVersion })
            .ToListAsync(ct);
    }

    // ExecuteUpdate no chequea el token de concurrencia: la versión va en el WHERE y 0 filas = 409.
    public async Task<Result> SoftDeleteAsync(int userId, int envaseId, byte[] rowVersion, CancellationToken ct)
    {
        var ahoraUtc = AhoraUtc;

        var filas = await _dbContext.Envase
            .Where(e => e.Id == envaseId && !e.IsDeleted && e.RowVersion == rowVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.IsDeleted, true)
                .SetProperty(e => e.DeletedUserId, userId)
                .SetProperty(e => e.DeletedDateUtc, ahoraUtc), ct);

        return filas == 0
            ? Result.Failure(Errors.Generales.RegistroModificado)
            : Result.Success();
    }

    private static bool EsCodigoDuplicado(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: SqlClaveDuplicada or SqlRestriccionUnicaViolada } sql
        && sql.Message.Contains(IndiceUnicoCodigo);
}
