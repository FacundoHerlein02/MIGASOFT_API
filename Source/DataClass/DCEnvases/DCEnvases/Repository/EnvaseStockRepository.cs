using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCCore.Persistence.Generated;
using Microsoft.EntityFrameworkCore;

namespace DCEnvases.Repository;

public class EnvaseStockRepository : IEnvaseStockRepository
{
    private readonly AppDbContext _dbContext;

    public EnvaseStockRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<EnvaseStockQueryResult>> GetStockAsync(int id, CancellationToken ct)
    {
        // Sin Include: el Select hace los JOIN. Envases y sucursales dados de baja no se muestran.
        var query = _dbContext.EnvaseStock
            .Where(x => !x.Envase.IsDeleted && !x.Sucursal.IsDeleted);

        if (id > 0)
            query = query.Where(x => x.EnvaseId == id);

        return await query
            .OrderBy(x => x.Sucursal.Descripcion)
            .ThenBy(x => x.Envase.Codigo)
            .Select(x => new EnvaseStockQueryResult
            {
                Id = x.Id,
                SucursalId = x.SucursalId,
                Sucursal = x.Sucursal.Descripcion,
                EnvaseId = x.EnvaseId,
                Codigo = x.Envase.Codigo,
                Envase = x.Envase.Descripcion,
                Stock = x.Stock
            })
            .ToListAsync(ct);
    }
}
