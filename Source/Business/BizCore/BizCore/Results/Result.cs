using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Results
{
    public class Result
    {
        protected static readonly IReadOnlyList<AppError> NoErrors = [];

        protected Result(IReadOnlyList<AppError> errors) => Errors = errors;

        public IReadOnlyList<AppError> Errors { get; }
        public bool IsSuccess => Errors.Count == 0;
        public AppError FirstError => Errors[0];

        public static Result Success() => new(NoErrors);
        public static Result Failure(params AppError[] errors) => errors.Length == 0
           ? throw new ArgumentException("Un fallo necesita al menos un error.", nameof(errors))
           : new(errors);
    }

    public sealed class Result<T> : Result
    {
        private Result(T? value, IReadOnlyList<AppError> errors) : base(errors) => Value = value;
        public T? Value { get; }
        public static Result<T> Success(T value) => new(value, NoErrors);
        public static new Result<T> Failure(params AppError[] errors) => errors.Length == 0
            ? throw new ArgumentException("Un fallo necesita al menos un error.", nameof(errors))
            : new(default, errors);              
    }
    
}
