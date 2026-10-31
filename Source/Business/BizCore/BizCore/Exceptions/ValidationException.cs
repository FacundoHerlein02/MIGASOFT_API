using BizCore.Results;
using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Exceptions
{
    public class ValidationException(AppError error) : Exception(error.Message)
    {
        public AppError Error { get; } = error;
    }
}
