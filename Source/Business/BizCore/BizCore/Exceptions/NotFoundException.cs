using BizCore.Results;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Exceptions
{
    public class NotFoundException(AppError error) : Exception(error.Message)
    {
        public AppError Error { get; } = error;
    }
}
