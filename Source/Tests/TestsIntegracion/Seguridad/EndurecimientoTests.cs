using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApiWeb.Middleware;
using BizSeguridad.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TestsIntegracion.Infraestructura;
using KestrelServerOptions = Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// La API detrás de un proxy inverso (la IP del cliente sale de X-Forwarded-For solo si la conexión viene de un proxy
/// de confianza), la validación del token cuando la base no responde y los topes de cada request (tamaño y tiempo).
/// </summary>
public class EndurecimientoTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string Proxy = "10.0.0.5";

    // Límite bajo y la red del proxy como confiable. Loopback ya lo es por defecto.
    private ApiFactory FactoryDetrasDeProxy() => new(Api.Cadena, new Dictionary<string, string>
    {
        ["Autenticacion:IngresosPorMinutoPorIp"] = "2",
        ["Proxies:Confiables:0"] = "10.0.0.0/24"
    });

    // TestServer deja fijar la IP de la conexión, que es la que el middleware compara con los proxies de confianza.
    private async Task<HttpStatusCode> IngresarDesdeAsync(ApiFactory factory, string conexion, string? reenviadaPor = null)
    {
        var contexto = await factory.Server.SendAsync(http =>
        {
            http.Request.Method = HttpMethods.Post;
            http.Request.Path = $"/{RutaSesiones}";
            http.Request.ContentType = "application/json";
            http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(
                """{ "nombreUsuario": "nadie", "clave": "una clave cualquiera" }"""));
            http.Connection.RemoteIpAddress = IPAddress.Parse(conexion);
            if (reenviadaPor is not null)
                http.Request.Headers["X-Forwarded-For"] = reenviadaPor;
        }, Ct);
        return (HttpStatusCode)contexto.Response.StatusCode;
    }

    private Task<int> EventosDesdeAsync(string ip) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE Ip = '{ip}'", Ct);

    [Fact]
    public async Task Detras_de_un_proxy_confiable_cada_cliente_tiene_su_propio_limite()
    {
        await using var factory = FactoryDetrasDeProxy();

        (await IngresarDesdeAsync(factory, Proxy, "203.0.113.7")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, Proxy, "203.0.113.7")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, Proxy, "203.0.113.7")).ShouldBe(HttpStatusCode.TooManyRequests);
        // Otro cliente detrás del mismo proxy no paga los intentos del primero.
        (await IngresarDesdeAsync(factory, Proxy, "203.0.113.8")).ShouldBe(HttpStatusCode.Unauthorized);

        // La bitácora guarda la IP del cliente, no la del proxy.
        (await EventosDesdeAsync("203.0.113.7")).ShouldBe(2);
        (await EventosDesdeAsync(Proxy)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_X_Forwarded_For_que_no_viene_de_un_proxy_confiable_se_ignora()
    {
        await using var factory = FactoryDetrasDeProxy();
        const string atacante = "198.51.100.9";

        // Cambiar el header en cada intento no le da un balde nuevo: cuenta su IP real.
        (await IngresarDesdeAsync(factory, atacante, "203.0.113.1")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, atacante, "203.0.113.2")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, atacante, "203.0.113.3")).ShouldBe(HttpStatusCode.TooManyRequests);

        (await EventosDesdeAsync(atacante)).ShouldBe(2);
    }

    [Fact]
    public async Task Las_IPv6_de_un_mismo_bloque_64_comparten_el_limite()
    {
        await using var factory = FactoryDetrasDeProxy();

        // Un cliente IPv6 suele tener el /64 entero: rotar la dirección no le da intentos nuevos.
        (await IngresarDesdeAsync(factory, Proxy, "2001:db8:1:2::1")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, Proxy, "2001:db8:1:2::2")).ShouldBe(HttpStatusCode.Unauthorized);
        (await IngresarDesdeAsync(factory, Proxy, "2001:db8:1:2:ffff::3")).ShouldBe(HttpStatusCode.TooManyRequests);
        (await IngresarDesdeAsync(factory, Proxy, "2001:db8:1:3::1")).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Proxies:Confiables:0", "10.0.0.300")]
    // IPAddress.TryParse acepta "10.1" como 10.0.0.1: un typo confiaría en otra IP.
    [InlineData("Proxies:Confiables:0", "10.1")]
    [InlineData("Proxies:Confiables:0", "10.0/8")]
    // Sin índice (Proxies__Confiables=...) no es una lista: se ignoraría y todos compartirían la IP del proxy.
    [InlineData("Proxies:Confiables", "10.0.0.5")]
    public async Task Un_proxy_confiable_mal_cargado_no_deja_arrancar_la_API(string clave, string valor)
    {
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { [clave] = valor });

        Should.Throw<InvalidOperationException>(() => factory.CreateClient()).Message.ShouldContain(valor);
    }

    [Fact]
    public async Task Si_la_base_no_responde_al_validar_el_token_responde_500_y_no_401()
    {
        var token = await Api.EmitirTokenAsync((await CrearUsuarioAsync("ana.caja")).GetProperty("id").GetInt32(), Ct);
        // La misma API, pero su base no existe: el primer acceso a la base es la validación de la sesión del token.
        var sinBase = new SqlConnectionStringBuilder(Api.Cadena) { InitialCatalog = "MIGASOFT_NoExiste_Tests" }.ConnectionString;
        await using var factory = new ApiFactory(sinBase);
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", token);

        using var respuesta = await cliente.GetAsync(RutaSesionActual, Ct);

        // Un 401 haría que la UI pida el login de nuevo y escondería la caída de la base.
        respuesta.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await respuesta.Content.ReadAsStringAsync(Ct)).ShouldContain("GEN_INESPERADO");
    }

    private static async Task<RespuestaApi> LeerAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        var texto = await respuesta.Content.ReadAsStringAsync(ct);
        return new RespuestaApi(respuesta.StatusCode, texto.Length == 0 ? default : JsonDocument.Parse(texto).RootElement.Clone());
    }

    [Fact]
    public async Task Un_body_mas_grande_que_el_limite_responde_413_sin_procesarse()
    {
        const int limite = 1024;
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { ["Limites:BytesPorRequest"] = $"{limite}" });
        using var cliente = factory.CreateClient();
        static string Ingreso(int largoClave) =>
            JsonSerializer.Serialize(new { nombreUsuario = "nadie", clave = new string('x', largoClave) });
        var largoSinClave = Ingreso(0).Length;

        // Justo en el límite se procesa (y el validador rechaza la clave larga); un byte más ya no se lee.
        using var enElLimite = await cliente.PostAsync(RutaSesiones,
            new StringContent(Ingreso(limite - largoSinClave), Encoding.UTF8, "application/json"), Ct);
        (await LeerAsync(enElLimite, Ct)).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        using var pasado = await cliente.PostAsync(RutaSesiones,
            new StringContent(Ingreso(limite - largoSinClave + 1), Encoding.UTF8, "application/json"), Ct);
        (await LeerAsync(pasado, Ct)).Debe(HttpStatusCode.RequestEntityTooLarge, "GEN_SOLICITUD_DEMASIADO_GRANDE");
    }

    // Sin Content-Length (chunked), Kestrel e IIS cortan la lectura con BadHttpRequestException. TestServer no tiene ese
    // límite: se prueba que el middleware la traduce al error del pedido en vez de un 500.
    [Theory]
    [InlineData(StatusCodes.Status413PayloadTooLarge, "GEN_SOLICITUD_DEMASIADO_GRANDE")]
    [InlineData(StatusCodes.Status400BadRequest, "GEN_SOLICITUD_INVALIDA")]
    public async Task Si_el_servidor_corta_la_lectura_del_body_responde_el_error_del_pedido_y_no_500(int status, string codigo)
    {
        var middleware = ActivatorUtilities.CreateInstance<ExceptionHandlingMiddleware>(Api.Servicios,
            (RequestDelegate)(_ => throw new BadHttpRequestException("El servidor cortó la lectura.", status)));
        using var cuerpo = new MemoryStream();
        var http = new DefaultHttpContext { RequestServices = Api.Servicios, Response = { Body = cuerpo } };

        await middleware.InvokeAsync(http);

        new RespuestaApi((HttpStatusCode)http.Response.StatusCode, JsonDocument.Parse(cuerpo.ToArray()).RootElement.Clone())
            .Debe((HttpStatusCode)status, codigo);
    }

    private const string LogCorte = "[INF] Pedido cortado por el cliente: POST /MIGASOFT/sesiones";
    private const string LogError = "[ERR] Excepción no manejada";

    private static int Veces(string log, string texto) => Regex.Count(log, Regex.Escape(texto));

    [Fact]
    public async Task Un_pedido_que_el_cliente_corta_queda_en_el_log_como_informacion_y_no_como_error_500()
    {
        await using var factory = new ApiFactory(Api.Cadena);
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var hasher = (HasherConPausa)factory.Services.GetRequiredService<IHasherClaves>();
        using var cliente = factory.CreateClient();
        var antes = await LogTests.LeerAsync(Api.Servicios, Ct);

        // El login se detiene en la verificación de la clave, el cliente se va y recién ahí la API sigue.
        var pausa = hasher.PausarProximaVerificacion();
        using var corte = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var ingreso = cliente.PostAsJsonAsync(RutaSesiones, new { nombreUsuario = "ana.caja", clave = Clave }, corte.Token);
        await pausa.LlegoAsync(Ct);
        await corte.CancelAsync();
        // El cliente de TestServer no termina hasta que la API termina el pedido: primero se la suelta.
        pausa.Seguir();
        await Should.ThrowAsync<OperationCanceledException>(ingreso);

        // La API termina el pedido después de que el cliente se fue: se espera a que lo registre.
        var log = antes;
        for (var intento = 0; intento < 50 && Veces(log, LogCorte) == Veces(antes, LogCorte); intento++)
        {
            await Task.Delay(200, Ct);
            log = await LogTests.LeerAsync(Api.Servicios, Ct);
        }

        Veces(log, LogCorte).ShouldBe(Veces(antes, LogCorte) + 1);
        Veces(log, LogError).ShouldBe(Veces(antes, LogError));
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    // Lo que lanza el pedido cuando el cliente se fue: la cancelación, o lo que SqlClient o EF hagan de ella.
    public static TheoryData<Exception> ExcepcionesDeUnPedidoCortado() =>
        [new OperationCanceledException(), new TaskCanceledException(), new InvalidOperationException("Operation cancelled by user.")];

    [Theory]
    [MemberData(nameof(ExcepcionesDeUnPedidoCortado))]
    public async Task Si_el_cliente_se_fue_no_se_arma_ninguna_respuesta(Exception excepcion)
    {
        var middleware = ActivatorUtilities.CreateInstance<ExceptionHandlingMiddleware>(Api.Servicios,
            (RequestDelegate)(_ => throw excepcion));
        using var cuerpo = new MemoryStream();
        using var cliente = new CancellationTokenSource();
        var http = new DefaultHttpContext { RequestServices = Api.Servicios, Response = { Body = cuerpo }, RequestAborted = cliente.Token };
        await cliente.CancelAsync();

        await middleware.InvokeAsync(http);

        http.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        cuerpo.Length.ShouldBe(0);
    }

    [Fact]
    public async Task Una_cancelacion_con_el_cliente_todavia_conectado_sigue_siendo_un_500()
    {
        var middleware = ActivatorUtilities.CreateInstance<ExceptionHandlingMiddleware>(Api.Servicios,
            (RequestDelegate)(_ => throw new OperationCanceledException()));
        using var cuerpo = new MemoryStream();
        var http = new DefaultHttpContext { RequestServices = Api.Servicios, Response = { Body = cuerpo } };

        await middleware.InvokeAsync(http);

        new RespuestaApi((HttpStatusCode)http.Response.StatusCode, JsonDocument.Parse(cuerpo.ToArray()).RootElement.Clone())
            .Debe(HttpStatusCode.InternalServerError, "GEN_INESPERADO");
    }

    [Fact]
    public async Task Un_request_que_supera_el_tiempo_maximo_se_cancela_con_504_y_no_escribe_nada()
    {
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { ["Limites:SegundosPorRequest"] = "1" });
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var hasher = (HasherConPausa)factory.Services.GetRequiredService<IHasherClaves>();
        using var cliente = factory.CreateClient();

        // El login se detiene después de verificar la clave hasta que vence el tiempo.
        var pausa = hasher.PausarProximaVerificacion();
        var ingreso = cliente.PostAsJsonAsync(RutaSesiones, new { nombreUsuario = "ana.caja", clave = Clave }, Ct);
        await pausa.LlegoAsync(Ct);
        await Task.Delay(TimeSpan.FromSeconds(1.5), Ct);
        pausa.Seguir();

        using var respuesta = await ingreso;
        (await LeerAsync(respuesta, Ct)).Debe(HttpStatusCode.GatewayTimeout, "GEN_TIEMPO_AGOTADO");
        // La cancelación llegó a la base antes de abrir la sesión.
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Si_el_tiempo_vence_con_la_consulta_SQL_corriendo_tambien_responde_504()
    {
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { ["Limites:SegundosPorRequest"] = "1" });
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        using var cliente = factory.CreateClient();

        // Otra conexión tiene tomada la tabla de sesiones: el login queda esperando dentro del INSERT cuando vence el
        // tiempo. SqlClient no avisa eso con OperationCanceledException sino con SqlException.
        await using var bloqueo = new SqlConnection(Api.Cadena);
        await bloqueo.OpenAsync(Ct);
        await using var transaccion = bloqueo.BeginTransaction();
        await using (var tomar = new SqlCommand("SELECT COUNT(*) FROM UsuarioSesion WITH (TABLOCKX, HOLDLOCK)", bloqueo, transaccion))
            await tomar.ExecuteScalarAsync(Ct);

        using var respuesta = await cliente.PostAsJsonAsync(RutaSesiones, new { nombreUsuario = "ana.caja", clave = Clave }, Ct);
        await transaccion.RollbackAsync(Ct);

        (await LeerAsync(respuesta, Ct)).Debe(HttpStatusCode.GatewayTimeout, "GEN_TIEMPO_AGOTADO");
        // La respuesta se rearma desde cero (Response.Clear): igual lleva los encabezados de seguridad.
        respuesta.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        respuesta.Headers.CacheControl!.NoStore.ShouldBeTrue();
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Theory]
    [InlineData("Limites:BytesPorRequest")]
    [InlineData("Limites:SegundosPorRequest")]
    public async Task Un_limite_en_cero_no_deja_arrancar_la_API(string clave)
    {
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { [clave] = "0" });

        Should.Throw<InvalidOperationException>(() => factory.CreateClient()).Message.ShouldContain("Limites");
    }

    // Una ruta que no es localhost: HSTS no se manda a localhost (UseHsts lo excluye a propósito).
    private static readonly Uri ServidorHttps = new("https://api.migasoft.test/");

    [Fact]
    public async Task Toda_respuesta_lleva_los_encabezados_de_seguridad_y_no_se_guarda_en_cache()
    {
        await using var factory = new ApiFactory(Api.Cadena);
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", await Api.EmitirTokenAsync(2, Ct));

        using var correcta = await cliente.GetAsync("MIGASOFT/alicuotas-iva", Ct);
        using var sinToken = await factory.CreateClient().GetAsync("MIGASOFT/alicuotas-iva", Ct);

        correcta.StatusCode.ShouldBe(HttpStatusCode.OK);
        sinToken.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        foreach (var respuesta in new[] { correcta, sinToken })
        {
            respuesta.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
            respuesta.Headers.GetValues("X-Frame-Options").ShouldBe(["DENY"]);
            respuesta.Headers.GetValues("Referrer-Policy").ShouldBe(["no-referrer"]);
            respuesta.Headers.CacheControl!.NoStore.ShouldBeTrue();
            respuesta.Headers.GetValues("Content-Security-Policy").ShouldBe(["default-src 'none'; frame-ancestors 'none'"]);
        }
    }

    [Fact]
    public async Task La_pagina_de_Swagger_no_lleva_la_politica_de_contenido_que_le_bloquearia_los_scripts()
    {
        await using var factory = new ApiFactory(Api.Cadena);

        using var swagger = await factory.CreateClient().GetAsync("swagger/index.html", Ct);

        swagger.StatusCode.ShouldBe(HttpStatusCode.OK);
        swagger.Headers.Contains("Content-Security-Policy").ShouldBeFalse();
        swagger.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public async Task HSTS_va_en_produccion_y_no_en_desarrollo(string entorno, bool conHsts)
    {
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string> { ["environment"] = entorno });
        using var cliente = factory.CreateClient(new() { BaseAddress = ServidorHttps });

        using var respuesta = await cliente.GetAsync("MIGASOFT/alicuotas-iva", Ct);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        respuesta.Headers.Contains("Strict-Transport-Security").ShouldBe(conHsts);
    }

    [Fact]
    public async Task Kestrel_no_anuncia_que_servidor_es()
    {
        await using var factory = new ApiFactory(Api.Cadena);

        factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value.AddServerHeader.ShouldBeFalse();
    }

    [Fact]
    public async Task Ni_las_claves_ni_los_tokens_ni_la_conexion_quedan_en_el_log()
    {
        const string claveEquivocada = "clave equivocada 1234";
        const string claveNueva = "harina 0000 leudante";
        await CrearConClaveAsync("ana.caja");
        (await IngresarAsync("ana.caja", claveEquivocada)).Debe(HttpStatusCode.Unauthorized);
        var ingreso = await IniciarAsync("ana.caja");
        var renovacion = TokensDe((await Api.PostAsync($"{RutaSesiones}/renovaciones", new { refreshToken = ingreso.Refresh }, Ct,
            ApiFixture.SinToken)).Debe(HttpStatusCode.Created));
        // El cambio de clave devuelve solo un token de acceso nuevo: el refresh sigue siendo el de la renovación.
        var cambio = (await Api.PutAsync("MIGASOFT/usuarios/actual/clave", new { claveActual = Clave, claveNueva }, Ct,
            renovacion.Acceso)).Debe(HttpStatusCode.OK).Data.GetProperty("accessToken").GetString()!;
        // Un error con el token en el pedido (la base no responde): el log del error no copia el pedido.
        var sinBase = new SqlConnectionStringBuilder(Api.Cadena) { InitialCatalog = "MIGASOFT_NoExiste_Tests" }.ConnectionString;
        await using (var factory = new ApiFactory(sinBase))
        {
            using var cliente = factory.CreateClient();
            cliente.DefaultRequestHeaders.Authorization = new("Bearer", cambio);
            (await cliente.GetAsync(RutaSesionActual, Ct)).StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        }

        var log = await LogTests.LeerAsync(Api.Servicios, Ct);

        string[] secretos = [Clave, claveEquivocada, claveNueva, ingreso.Acceso, ingreso.Refresh, renovacion.Acceso,
            renovacion.Refresh, cambio, ApiFactory.ClaveFirma, Api.Cadena, sinBase];
        foreach (var secreto in secretos)
            log.ShouldNotContain(secreto);
    }
}
