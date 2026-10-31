using BizCore.Results;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Interfaces
{
    public interface IReadOnlyRepository<T,Tkey>
    {
        Task<Result<T>> GetByIdAsync(Tkey id, CancellationToken ct);     
        Task<IEnumerable<T>> GetAllAsync(CancellationToken ct);        
    }
}
