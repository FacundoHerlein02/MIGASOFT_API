using ApiWeb.Responses;
using BizCore.Results;

namespace ApiWeb.Extensions;

public static class ApiErrorExtensions
{
    public static ApiError ToApiError(this AppError error, string? field = null) =>
        new(error.Code, error.Type.ToString(), error.Message, field);

    /// <summary>La respuesta de error de siempre, para lo que responde el pipeline sin pasar por un controller.</summary>
    public static ApiResponse<object> ToApiResponse(this AppError error) => new()
    {
        IsSuccess = false,
        Message = error.Message,
        Errors = [error.ToApiError()]
    };
}
