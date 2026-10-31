using BizCore.Results;

namespace BizEnvases.Interfaces
{
    //Interfaz generica   
    public interface IRepository<T>
    {
        Task<Result<T>> GetByIdAsync(int id, CancellationToken ct);
        Task<IEnumerable<T>> GetAllAsync(CancellationToken ct);
        Task AddAsync(T entity, CancellationToken ct);
        Task<Result> UpdateAsync(T entity, CancellationToken ct);
    }
}
