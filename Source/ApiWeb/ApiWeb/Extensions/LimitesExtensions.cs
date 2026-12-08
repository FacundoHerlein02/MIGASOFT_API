using BizCore.Results;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.Extensions.Options;

namespace ApiWeb.Extensions;

/// <summary>
/// Topes de cada request (sección "Limites"): un body más grande que <see cref="OpcionesLimites.BytesPorRequest"/>
/// recibe 413 <c>GEN_SOLICITUD_DEMASIADO_GRANDE</c> sin leerse, y un request que tarda más que
/// <see cref="OpcionesLimites.SegundosPorRequest"/> se cancela (también su consulta SQL) con 504 <c>GEN_TIEMPO_AGOTADO</c>.
/// Así un pedido enorme o colgado no ocupa memoria, hilos ni conexiones de la base.
/// </summary>
public static class LimitesExtensions
{
    public static IServiceCollection AddLimites(this IServiceCollection services, IConfiguration configuration)
    {
        var opciones = OpcionesLimites.Leer(configuration);
        services.AddSingleton(Options.Create(opciones));
        services.AddRequestTimeouts(timeouts => timeouts.DefaultPolicy = new RequestTimeoutPolicy
        {
            Timeout = TimeSpan.FromSeconds(opciones.SegundosPorRequest),
            TimeoutStatusCode = StatusCodes.Status504GatewayTimeout,
            WriteTimeoutResponse = http =>
                http.Response.WriteAsJsonAsync(Errors.Generales.TiempoAgotado.ToApiResponse(), CancellationToken.None)
        });
        return services;
    }

    /// <summary>Va después del manejo de excepciones: lo que corta el servidor al leer el body sale con el ApiResponse.</summary>
    public static IApplicationBuilder UseLimites(this IApplicationBuilder app)
    {
        app.Use(LimitarTamanoAsync);
        // El timeout no corre con un debugger adjunto (decisión de ASP.NET Core): depurando, nada se corta.
        app.UseRequestTimeouts();
        app.Use(TraducirCancelacionAsync);
        return app;
    }

    // UseRequestTimeouts solo responde 504 ante una OperationCanceledException. Si el tiempo vence con una consulta
    // corriendo, SqlClient lanza SqlException ("operación cancelada por el usuario", y EF la envuelve en
    // DbUpdateException al guardar): sin esto saldría 500 y quedaría como error en el log.
    private static async Task TraducirCancelacionAsync(HttpContext http, RequestDelegate next)
    {
        try
        {
            await next(http);
        }
        catch (Exception ex) when (ex is not OperationCanceledException
                                   && http.Features.Get<IHttpRequestTimeoutFeature>()?.RequestTimeoutToken.IsCancellationRequested == true)
        {
            throw new OperationCanceledException("Venció el tiempo máximo del request.", ex, http.RequestAborted);
        }
    }

    private static async Task LimitarTamanoAsync(HttpContext http, RequestDelegate next)
    {
        var maximo = http.RequestServices.GetRequiredService<IOptions<OpcionesLimites>>().Value.BytesPorRequest;

        // Kestrel e IIS cortan la lectura cuando el body se pasa, aunque no traiga Content-Length (BadHttpRequestException,
        // la traduce ExceptionHandlingMiddleware). Su default es 30 MB.
        var tamano = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (tamano is { IsReadOnly: false })
            tamano.MaxRequestBodySize = maximo;

        // Con Content-Length se sabe antes de leer nada.
        if (http.Request.ContentLength > maximo)
        {
            http.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await http.Response.WriteAsJsonAsync(Errors.Generales.SolicitudDemasiadoGrande.ToApiResponse(), http.RequestAborted);
            return;
        }

        await next(http);
    }
}
