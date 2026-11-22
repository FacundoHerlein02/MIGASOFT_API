using BizCore.Results;

namespace BizCore.Interfaces;

public interface IReadOnlyRepository<T,Tkey>
{
    Task<Result<T>> GetByIdAsync(Tkey id, CancellationToken ct);     
    Task<IEnumerable<T>> GetAllAsync(CancellationToken ct);        
}
