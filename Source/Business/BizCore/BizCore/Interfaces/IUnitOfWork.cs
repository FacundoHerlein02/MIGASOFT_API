using BizCore.Results;

namespace BizCore.Interfaces;

/// <summary>
/// Límite transaccional de un caso de uso. Commit si la operación devuelve un Result exitoso;
/// rollback si devuelve un fallo o lanza una excepción.
/// </summary>
public interface IUnitOfWork
{
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct)
        where TResult : Result;
}
