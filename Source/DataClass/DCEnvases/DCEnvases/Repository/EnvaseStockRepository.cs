using BizEnvases.Entities;
using BizEnvases.Interfaces;
using BizEnvases.QueryResults;
using DCEnvases.DTO;
using DCCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace DCEnvases.Repository
{
    public class EnvaseStockRepository : IEnvaseStockRepository
    {
        private readonly AppDbContext _dbContext;

        public EnvaseStockRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<EnvaseStockQueryResult>> GetStockAsync(int id, CancellationToken ct)
        {
            var query = _dbContext.EnvasesStock
                .Include(x => x.Sucursal)
                .Include(x => x.Envase)
                .AsQueryable();

            if (id > 0)
                query = query.Where(x => x.IdEnvase == id);

            return await query
                .OrderBy(x => x.Sucursal.Descripcion)
                .ThenBy(x => x.Envase.Codigo)
                .Select(x => new EnvaseStockQueryResult
                {
                    Id = x.Id,
                    IdSucursal = x.IdSucursal,
                    Sucursal = x.Sucursal.Descripcion,
                    IdEnvase = x.IdEnvase,
                    Codigo = x.Envase.Codigo,
                    Envase = x.Envase.Descripcion,
                    Stock = x.Stock
                })
                .ToListAsync(ct);
        }
    }
}
