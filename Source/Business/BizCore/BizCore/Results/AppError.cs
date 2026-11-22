namespace BizCore.Results;

public sealed record AppError(ErrorType Type, string Code, string Message);
