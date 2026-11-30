using BizCore.Interfaces;
using BizCore.Results;
using DCCore.Persistence.Generated;

namespace DCCore.Transactions;

public sealed class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct)
        where TResult : Result
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

        var result = await operation(ct);

        if (result.IsSuccess)
        {
            await transaction.CommitAsync(ct);
            return result;
        }

        // Sin commit, el dispose hace rollback. Se limpia el tracker para no arrastrar cambios fallidos.
        dbContext.ChangeTracker.Clear();
        return result;
    }
}


