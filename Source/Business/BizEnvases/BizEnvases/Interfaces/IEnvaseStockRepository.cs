using BizEnvases.Entities;
using BizEnvases.QueryResults;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Interfaces
{
    public interface IEnvaseStockRepository
    {
        Task<IEnumerable<EnvaseStockQueryResult>> GetStockAsync(int id, CancellationToken ct);
    }
}
