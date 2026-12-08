using ApiWeb.Extensions;
using ApiWeb.Responses;
using BizCore.Results;
namespace ApiWeb.Middleware;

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
        catch (Exception ex) when (context.RequestAborted.IsCancellationRequested)
        {
            // El cliente se fue (cerró la ventana, se cortó la red o canceló el pedido): no hay a quién responderle y
            // no es una falla de la API. Lo que se lanza es la cancelación o lo que SqlClient y EF hacen de ella.
            logger.LogInformation("Pedido cortado por el cliente: {Metodo} {Ruta} ({Excepcion})",
                context.Request.Method, context.Request.Path, ex.GetType().Name);
        }
        catch (BadHttpRequestException ex) when (!context.Response.HasStarted)
        {
            // El servidor cortó la lectura del body (más grande que el límite, cortado o demasiado lento): es un error
            // del pedido, no de la API. Sin esto saldría como 500 y quedaría como error en el log.
            logger.LogInformation("Request rechazado por el servidor ({Status}): {Motivo} {Metodo} {Ruta}",
                ex.StatusCode, ex.Message, context.Request.Method, context.Request.Path);
            var error = ex.StatusCode == StatusCodes.Status413PayloadTooLarge
                ? Errors.Generales.SolicitudDemasiadoGrande
                : Errors.Generales.SolicitudInvalida;
            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(error.ToApiResponse());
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
