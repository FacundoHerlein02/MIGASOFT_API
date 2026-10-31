using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Results
{
    public sealed record AppError(ErrorType Type, string Code, string Message);
}
