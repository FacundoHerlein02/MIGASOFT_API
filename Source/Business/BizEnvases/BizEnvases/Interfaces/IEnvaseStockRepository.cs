using BizEnvases.QueryResults;

namespace BizEnvases.Interfaces;

public interface IEnvaseStockRepository
{
    Task<IEnumerable<EnvaseStockQueryResult>> GetStockAsync(int id, CancellationToken ct);
}
