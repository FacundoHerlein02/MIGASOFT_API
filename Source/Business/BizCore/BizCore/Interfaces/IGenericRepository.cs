using BizCore.Results;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Interfaces
{    
    //Repo generico para entities
    public interface IGenericRepository<T>
    {       
         Task<Result<T>> AddAsync(T entity,CancellationToken ct);
         Task<Result<T>> UpdateAsync(T entity,CancellationToken ct);
    }
}
