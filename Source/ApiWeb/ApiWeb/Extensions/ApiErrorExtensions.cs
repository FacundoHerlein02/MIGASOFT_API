using ApiWeb.Responses;
using BizCore.Results;

namespace ApiWeb.Extensions
{
    public static class ApiErrorExtensions
    {
        public static ApiError ToApiError(this AppError error, string? field = null) =>
            new(error.Code, error.Type.ToString(), error.Message, field);
    }
}
