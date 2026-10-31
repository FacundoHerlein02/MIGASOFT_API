using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Interfaces
{
    public interface IEnvaseBrowseRepository<T>
    {
        Task<IEnumerable<T>> BrowseAsync(string text, int limit,CancellationToken ct);
    }
}
