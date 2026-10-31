using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Interfaces
{
    public interface IGenericBrowseRepository <T> where T : class
    {
        Task<IEnumerable<T>> BrowseAsync(string text, int limit,CancellationToken ct);
    }
}
