using BizCore.Interfaces;
using BizCore.Results;
using DCCore.Persistence.Generated;

namespace DCCore.Transactions;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    
    public async Task<Result<T>> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        CancellationToken ct)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        var result = await operation(ct);

        if (result.IsSuccess)
        {
            await transaction.CommitAsync(ct);
            return result;
        }

        dbContext.ChangeTracker.Clear();
        return result;
    }
}
