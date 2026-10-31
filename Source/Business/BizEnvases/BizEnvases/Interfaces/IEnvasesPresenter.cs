using System;
using System.Collections.Generic;
using System.Text;

namespace BizEnvases.Interfaces
{
    public interface IEnvasesPresenter<TInput, TOutput>
    {
        IEnumerable<TOutput> Present(IEnumerable<TInput> data);
    }
}
