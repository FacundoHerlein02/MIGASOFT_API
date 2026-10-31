using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizCore.Results;
namespace ApiWeb.Middleware
{
    public class ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (Exception ex)
            {
                var traceId = context.TraceIdentifier;

                logger.LogError(ex,
                    "Excepción no manejada. TraceId={TraceId} {Metodo} {Ruta}",
                    traceId, context.Request.Method, context.Request.Path);

                await HandleExceptionAsync(context, ex, traceId);
            }
        }
        private async Task HandleExceptionAsync(HttpContext context, Exception ex, string traceId)
        {
            var error = Errors.Generales.Inesperado;

            var message = env.IsDevelopment()
                ? ex.Message
                : $"{error.Message} Referencia: {traceId}";

            var response = new ApiResponse<object>
            {
                IsSuccess = false,
                Message = message,
                Errors = [error.ToApiError()]
            };

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(response);
        } 
    }
}
