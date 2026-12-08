namespace ApiWeb.Extensions;

/// <summary>
/// Encabezados de seguridad en toda respuesta. La API solo devuelve JSON a un cliente propio (hoy WPF, mañana Angular):
/// nadie la tiene que mostrar en un frame, interpretar como otro tipo de contenido ni guardar en una caché (las
/// respuestas llevan tokens y datos de clientes). Fuera de Development, además, HSTS: un navegador que ya entró por
/// HTTPS no vuelve a intentar por HTTP. HttpClient (WPF) lo ignora; lo usan los navegadores.
/// </summary>
public static class EncabezadosSeguridadExtensions
{
    // La interfaz de Swagger (solo en Development) carga scripts y estilos: la política de contenido se los bloquearía.
    private const string RutaSwagger = "/swagger";

    private const string PoliticaContenido = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>Va primero, después de UseForwardedHeaders: HSTS necesita saber si el cliente llegó por HTTPS.</summary>
    public static IApplicationBuilder UseEncabezadosSeguridad(this IApplicationBuilder app, IHostEnvironment entorno)
    {
        if (!entorno.IsDevelopment())
            app.UseHsts();
        app.Use(AgregarEncabezadosAsync);
        return app;
    }

    private static Task AgregarEncabezadosAsync(HttpContext http, RequestDelegate next)
    {
        // Al empezar la respuesta y no antes: así también los lleva una respuesta que se rearma desde cero (timeout, error).
        http.Response.OnStarting(() =>
        {
            var encabezados = http.Response.Headers;
            encabezados.XContentTypeOptions = "nosniff";
            encabezados.XFrameOptions = "DENY";
            encabezados["Referrer-Policy"] = "no-referrer";
            encabezados.CacheControl = "no-store";
            if (!http.Request.Path.StartsWithSegments(RutaSwagger))
                encabezados.ContentSecurityPolicy = PoliticaContenido;
            return Task.CompletedTask;
        });
        return next(http);
    }
}
