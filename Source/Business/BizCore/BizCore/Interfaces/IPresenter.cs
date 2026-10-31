using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Interfaces
{
    public interface IPresenter<TInput, TOutput>
    {
        IEnumerable<TOutput> Present(IEnumerable<TInput> data);
    }
}
