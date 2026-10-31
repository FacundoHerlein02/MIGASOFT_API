using ApiWeb.Responses;
using BizCore.Results;
using Microsoft.AspNetCore.Mvc;

namespace ApiWeb.Extensions
{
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
        
        private static ObjectResult ToErrorResult(Result result)
        {
            var status = result.FirstError.Type switch
            {
                ErrorType.Validation => StatusCodes.Status400BadRequest,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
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
}
