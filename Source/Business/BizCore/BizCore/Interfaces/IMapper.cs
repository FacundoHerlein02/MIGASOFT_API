using System;
using System.Collections.Generic;
using System.Text;
namespace BizCore.Interfaces
{
    public interface IMapper <TInput,TOutput>
    {        
        TOutput Map(TInput input);
    }
}
