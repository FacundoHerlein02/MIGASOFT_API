using ApiWeb.Responses;
using BizCore.Results;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Extensions;

public static class ResultExtensions
{
    public static ActionResult ToActionResult(this Result result, string? successMessage = null) =>
    result.IsSuccess
    ? new OkObjectResult(new ApiResponse<object> { IsSuccess = true, Message = successMessage })
    : ToErrorResult(result);

    public static ActionResult ToActionResult<T>(this Result<T> result, string? successMessage = null) =>
        result.IsSuccess
            ? new OkObjectResult(new ApiResponse<object> { IsSuccess = true, Data = result.Value, Message = successMessage })
            : ToErrorResult(result);
    
    /// <summary>Igual que el anterior, pero si salió bien traduce el valor al contrato con <paramref name="presentar"/>.</summary>
    public static ActionResult ToActionResult<T, TDto>(this Result<T> result, Func<T, TDto> presentar, string? successMessage = null) =>
        result.IsSuccess
            ? new OkObjectResult(new ApiResponse<object> { IsSuccess = true, Data = presentar(result.Value!), Message = successMessage })
            : ToErrorResult(result);

    /// <summary>
    /// Para un alta: si salió bien responde 201 Created, con la URL del recurso nuevo en el header Location
    /// (armada con la ruta <paramref name="routeName"/>) y el valor traducido con <paramref name="presentar"/>.
    /// </summary>
    public static ActionResult ToCreatedResult<T, TDto>(this Result<T> result, string routeName,
        Func<T, object> routeValues, Func<T, TDto> presentar, string? successMessage = null) =>
        result.IsSuccess
            ? new CreatedAtRouteResult(routeName, routeValues(result.Value!),
                new ApiResponse<object> { IsSuccess = true, Data = presentar(result.Value!), Message = successMessage })
            : ToErrorResult(result);

    private static ObjectResult ToErrorResult(Result result)
    {
        var status = result.FirstError.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.PayloadTooLarge => StatusCodes.Status413PayloadTooLarge,
            ErrorType.Timeout => StatusCodes.Status504GatewayTimeout,
            ErrorType.Unexpected => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        return new ObjectResult(new ApiResponse<object>
        {
            IsSuccess = false,
            Message = result.FirstError.Message,
            Errors = result.Errors.Select(e => e.ToApiError()).ToList()
        })
        { StatusCode = status };
    }
}    
