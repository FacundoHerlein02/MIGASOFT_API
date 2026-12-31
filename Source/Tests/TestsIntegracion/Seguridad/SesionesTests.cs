using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ApiWeb.Autenticacion;
using BizSeguridad.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Login de punta a punta (POST sesiones) y la validación del token en cada request (GET sesiones/actual):
/// bloqueo, bitácora, rehash, y el corte inmediato cuando algo cambia en la base.
/// </summary>
public partial class SesionesTests(ApiFixture api) : PruebaSeguridad(api)
{
    private Task<T> DatoAsync<T>(string columna, int usuarioId) =>
        Api.EscalarAsync<T>($"SELECT {columna} FROM Usuario WHERE Id = {usuarioId}", Ct);

    private static string[] Permisos(JsonElement usuario) =>
        [.. usuario.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()!)];

    [Fact]
    public async Task Login_correcto_devuelve_201_con_los_tokens_y_los_permisos_efectivos()
    {
        var grupo = await CrearGrupoAsync("CAJA", "CLIENTES_VER", "ARTICULOS_VER");
        var id = (await CrearConClaveAsync("ana.caja", [grupo],
            [new { permisoId = await PermisoIdAsync("ARTICULOS_VER"), permitido = false }])).GetProperty("id").GetInt32();
        await Api.EjecutarSqlAsync($"UPDATE Usuario SET IntentosFallidos = 3 WHERE Id = {id}", Ct);

        var respuesta = (await IngresarAsync(" ana.caja ")).Debe(HttpStatusCode.Created);

        respuesta.RutaCreada.ShouldBe(RutaSesionActual);
        var data = respuesta.Data;
        data.GetProperty("accessToken").GetString().ShouldNotBeNullOrWhiteSpace();
        var usuario = data.GetProperty("usuario");
        usuario.GetProperty("id").GetInt32().ShouldBe(id);
        usuario.GetProperty("debeCambiarClave").GetBoolean().ShouldBeFalse();
        // El denegar individual le gana al grupo.
        Permisos(usuario).ShouldBe(["CLIENTES_VER"]);

        // Del refresh token solo queda su SHA-256, y la sesión dura 12 horas desde el login. Las dos fechas se toman con
        // milisegundos de diferencia: se comparan en segundos, porque DATEDIFF en minutos cuenta cambios de minuto.
        var refresh = data.GetProperty("refreshToken").GetString()!;
        (await Api.EscalarAsync<int>($"""
            SELECT COUNT(*) FROM UsuarioSesion
            WHERE UsuarioId = {id} AND RefreshTokenHash = HASHBYTES('SHA2_256', CAST('{refresh}' AS VARCHAR(100)))
              AND DATEDIFF(SECOND, CreatedDateUtc, ExpiraDateUtc) BETWEEN 43195 AND 43200 AND Cliente = '{ClienteApp}'
            """, Ct)).ShouldBe(1);
        (await DatoAsync<int>("IntentosFallidos", id)).ShouldBe(0);
        (await DatoAsync<DateTime>("UltimoIngresoDateUtc", id)).ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(-1));
        (await EventosAsync(id, TiposEventoSeguridad.LoginOk)).ShouldBe(1);
    }

    [Fact]
    public async Task Con_el_token_la_sesion_actual_devuelve_el_usuario_y_lee_los_permisos_de_la_base()
    {
        var grupo = await CrearGrupoAsync("CAJA", "CLIENTES_VER");
        await CrearConClaveAsync("ana.caja", [grupo]);
        var token = await TokenAsync("ana.caja");

        var actual = (await Api.GetAsync(RutaSesionActual, Ct, token)).Debe(HttpStatusCode.OK).Data;
        actual.GetProperty("usuario").GetProperty("nombreUsuario").GetString().ShouldBe("ana.caja");
        Permisos(actual.GetProperty("usuario")).ShouldBe(["CLIENTES_VER"]);

        // Un permiso nuevo en el grupo se ve con el mismo token: no viaja en el JWT.
        await Api.EjecutarSqlAsync($"""
            INSERT GrupoPermiso (GrupoId, PermisoId, CreateUserId)
            SELECT {grupo}, Id, 1 FROM Permiso WHERE Codigo = 'ARTICULOS_VER'
            """, Ct);
        Permisos((await Api.GetAsync(RutaSesionActual, Ct, token)).Debe(HttpStatusCode.OK).Data.GetProperty("usuario"))
            .ShouldBe(["ARTICULOS_VER", "CLIENTES_VER"]);
    }

    [Fact]
    public async Task Sin_token_o_con_un_token_falso_responde_401()
    {
        await CrearConClaveAsync("ana.caja");
        var token = await TokenAsync("ana.caja");
        var otraClave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 48)));
        var firmadoConOtraClave = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = OpcionesAutenticacion.Emisor,
            Audience = OpcionesAutenticacion.Emisor,
            Expires = DateTime.UtcNow.AddMinutes(5),
            Claims = new JsonWebToken(token).Claims.Where(c => c.Type is "sub" or "sid" or "stamp")
                .ToDictionary(c => c.Type, c => (object)c.Value),
            SigningCredentials = new SigningCredentials(otraClave, SecurityAlgorithms.HmacSha256)
        });

        (await Api.GetAsync(RutaSesionActual, Ct, ApiFixture.SinToken)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await Api.GetAsync(RutaSesionActual, Ct, "no-es-un-token")).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await Api.GetAsync(RutaSesionActual, Ct, firmadoConOtraClave)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await Api.GetAsync(RutaSesionActual, Ct, token)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Desactivar_al_usuario_corta_su_token_al_instante()
    {
        var usuario = await CrearConClaveAsync("ana.caja");
        var token = await TokenAsync("ana.caja");

        // Cargar la clave y el login tocan la fila: el PUT va con la versión actual.
        (await ModificarUsuarioAsync(await UsuarioAsync(usuario.GetProperty("id").GetInt32()), activo: false)).Debe(HttpStatusCode.OK);

        (await Api.GetAsync(RutaSesionActual, Ct, token)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
    }

    [Theory]
    [InlineData("UPDATE Usuario SET SecurityStamp = NEWID() WHERE NombreUsuario = 'ana.caja'")]
    [InlineData("UPDATE UsuarioSesion SET RevocadoDateUtc = SYSUTCDATETIME(), MotivoRevocacion = 'LOGOUT'")]
    [InlineData("UPDATE UsuarioSesion SET CreatedDateUtc = DATEADD(HOUR, -13, SYSUTCDATETIME()), ExpiraDateUtc = DATEADD(HOUR, -1, SYSUTCDATETIME())")]
    public async Task Un_stamp_nuevo_o_una_sesion_cerrada_o_vencida_invalidan_el_token(string cambio)
    {
        await CrearConClaveAsync("ana.caja");
        var token = await TokenAsync("ana.caja");

        await Api.EjecutarSqlAsync(cambio, Ct);

        (await Api.GetAsync(RutaSesionActual, Ct, token)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
    }

    [Fact]
    public async Task Clave_incorrecta_y_usuario_inexistente_responden_igual_y_el_nombre_tipeado_no_se_guarda()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();

        var incorrecta = (await IngresarAsync("ana.caja", "otra clave cualquiera"))
            .Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        var inexistente = (await IngresarAsync("clave.en.el.campo.equivocado"))
            .Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");

        inexistente.Cuerpo.GetProperty("message").GetString().ShouldBe(incorrecta.Cuerpo.GetProperty("message").GetString());
        (await DatoAsync<int>("IntentosFallidos", id)).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.LoginFallido)).ShouldBe(1);
        (await Api.EscalarAsync<int>("""
            SELECT COUNT(*) FROM UsuarioEventoSeguridad
            WHERE UsuarioId IS NULL AND Tipo = 'LOGIN_FALLIDO' AND Detalle IS NULL
            """, Ct)).ShouldBe(1);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task El_quinto_intento_fallido_bloquea_15_minutos_aunque_despues_la_clave_sea_correcta()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();

        for (var intento = 1; intento < 5; intento++)
            (await IngresarAsync("ana.caja", "otra clave cualquiera")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        var quinto = (await IngresarAsync("ana.caja", "otra clave cualquiera")).Debe(HttpStatusCode.Unauthorized, "SEG_USUARIO_BLOQUEADO");
        quinto.Cuerpo.GetProperty("message").GetString().ShouldBe(
            "Usuario bloqueado por intentos fallidos. Probá de nuevo en 15 minutos.");

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_USUARIO_BLOQUEADO");

        (await EventosAsync(id, TiposEventoSeguridad.LoginFallido)).ShouldBe(5);
        (await EventosAsync(id, TiposEventoSeguridad.Bloqueo)).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.LoginRechazado)).ShouldBe(1);
        (await Api.EscalarAsync<int>($"""
            SELECT DATEDIFF(SECOND, SYSUTCDATETIME(), BloqueadoHastaDateUtc) FROM Usuario WHERE Id = {id}
            """, Ct)).ShouldBeInRange(14 * 60, 15 * 60);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Vencido_el_bloqueo_vuelve_a_ingresar_y_arranca_de_cero()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        await Api.EjecutarSqlAsync(
            $"UPDATE Usuario SET IntentosFallidos = 2, BloqueadoHastaDateUtc = DATEADD(SECOND, -1, SYSUTCDATETIME()) WHERE Id = {id}", Ct);

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Created);

        (await DatoAsync<int>("IntentosFallidos", id)).ShouldBe(0);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Usuario WHERE Id = {id} AND BloqueadoHastaDateUtc IS NULL", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Intentos_fallidos_simultaneos_bloquean_una_sola_vez()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        await Api.EjecutarSqlAsync($"UPDATE Usuario SET IntentosFallidos = 3 WHERE Id = {id}", Ct);

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => IngresarAsync("ana.caja", "otra clave cualquiera")));

        (await EventosAsync(id, TiposEventoSeguridad.Bloqueo)).ShouldBe(1);
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM Usuario WHERE Id = {id} AND BloqueadoHastaDateUtc > SYSUTCDATETIME()", Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Inactivo_con_la_clave_correcta_no_ingresa_y_queda_como_rechazado()
    {
        var usuario = await CrearConClaveAsync("ana.caja");
        var id = usuario.GetProperty("id").GetInt32();
        // Cargar la clave y el login tocan la fila: el PUT va con la versión actual.
        (await ModificarUsuarioAsync(await UsuarioAsync(usuario.GetProperty("id").GetInt32()), activo: false)).Debe(HttpStatusCode.OK);

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");

        (await EventosAsync(id, TiposEventoSeguridad.LoginRechazado)).ShouldBe(1);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Sin_clave_asignada_no_ingresa()
    {
        var id = (await CrearUsuarioAsync("ana.caja")).GetProperty("id").GetInt32();

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");

        (await EventosAsync(id, TiposEventoSeguridad.LoginFallido)).ShouldBe(1);
    }

    [Fact]
    public async Task Un_hash_con_menos_iteraciones_se_reemplaza_en_el_ingreso()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var viejo = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { IterationCount = 100_000 }))
            .HashPassword(new object(), Clave);
        await GuardarHashAsync(id, viejo);

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Created);

        var nuevo = await DatoAsync<string>("ClaveHash", id);
        nuevo.ShouldNotBe(viejo);
        new HasherClaves().Verificar(nuevo, Clave).ShouldBe(ResultadoVerificacionClave.Correcta);
    }

    [Fact]
    public async Task Sin_usuario_o_sin_clave_responde_400()
    {
        (await Api.PostAsync(RutaSesiones, new { nombreUsuario = "", clave = "" }, Ct, ApiFixture.SinToken))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA", "GEN_SOLICITUD_INVALIDA");
        (await Api.PostAsync(RutaSesiones, new { nombreUsuario = "ana", clave = new string('x', 257) }, Ct, ApiFixture.SinToken))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
    }

    [Fact]
    public async Task Superado_el_limite_de_intentos_por_IP_responde_429()
    {
        // Instancia propia con límite bajo: la de la suite lo tiene alto para no cortar los demás tests.
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string>
        {
            ["Autenticacion:IngresosPorMinutoPorIp"] = "2"
        });
        using var cliente = factory.CreateClient();
        var login = new { nombreUsuario = "nadie", clave = "una clave cualquiera" };

        for (var intento = 1; intento <= 2; intento++)
            (await cliente.PostAsJsonAsync(RutaSesiones, login, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var rechazado = await cliente.PostAsJsonAsync(RutaSesiones, login, Ct);

        rechazado.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await rechazado.Content.ReadAsStringAsync(Ct)).ShouldContain("SEG_DEMASIADOS_INTENTOS");
        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM UsuarioEventoSeguridad", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task El_login_la_renovacion_y_el_cambio_de_clave_comparten_el_limite_por_IP()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var token = await Api.EmitirTokenAsync(id, Ct);
        await using var factory = new ApiFactory(Api.Cadena, new Dictionary<string, string>
        {
            ["Autenticacion:IngresosPorMinutoPorIp"] = "2"
        });
        using var cliente = factory.CreateClient();

        // Un pedido a cada uno: si alguno tuviera su propio balde (o ninguno), el tercero pasaría.
        (await cliente.PostAsJsonAsync(RutaSesiones, new { nombreUsuario = "nadie", clave = "una clave cualquiera" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await cliente.PostAsJsonAsync($"{RutaSesiones}/renovaciones", new { refreshToken = "no-existe" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var cambio = new HttpRequestMessage(HttpMethod.Put, "MIGASOFT/usuarios/actual/clave")
        {
            Content = JsonContent.Create(new { claveActual = Clave, claveNueva = "harina 0000 leudante" })
        };
        cambio.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var rechazado = await cliente.SendAsync(cambio, Ct);

        rechazado.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await rechazado.Content.ReadAsStringAsync(Ct)).ShouldContain("SEG_DEMASIADOS_INTENTOS");
        // El cambio no llegó a aplicarse.
        (await EventosAsync(id, TiposEventoSeguridad.CambioClave)).ShouldBe(0);
    }

    [Fact]
    public async Task El_token_de_acceso_lleva_solo_la_sesion_y_vence_a_los_15_minutos()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();

        var jwt = new JsonWebToken((await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Created)
            .Data.GetProperty("accessToken").GetString()!);

        // Los permisos no van en el token: se leen de la base en cada request, así quitarlos corta al instante.
        jwt.Claims.Select(c => c.Type).Order(StringComparer.Ordinal)
            .ShouldBe(["aud", "exp", "iat", "iss", "nbf", "sid", "stamp", "sub"]);
        jwt.Alg.ShouldBe(SecurityAlgorithms.HmacSha256);
        jwt.Issuer.ShouldBe(OpcionesAutenticacion.Emisor);
        jwt.Audiences.ShouldBe([OpcionesAutenticacion.Emisor]);
        jwt.Subject.ShouldBe(id.ToString(CultureInfo.InvariantCulture));
        Guid.Parse(jwt.GetClaim("sid").Value).ShouldBe(await Api.EscalarAsync<Guid>(
            $"SELECT FamiliaId FROM UsuarioSesion WHERE UsuarioId = {id}", Ct));
        Guid.Parse(jwt.GetClaim("stamp").Value).ShouldBe(await DatoAsync<Guid>("SecurityStamp", id));
        (jwt.ValidTo - jwt.IssuedAt).ShouldBe(TimeSpan.FromMinutes(15));
        jwt.ValidFrom.ShouldBe(jwt.IssuedAt);
    }

    [Fact]
    public async Task Los_intentos_contra_SISTEMA_no_modifican_su_fila()
    {
        const string fila = "SELECT CONVERT(varchar(20), RowVersion, 1) FROM Usuario WHERE Id = 1";
        var antes = await Api.EscalarAsync<string>(fila, Ct);

        for (var intento = 1; intento <= 6; intento++)
            (await IngresarAsync("SISTEMA", "una clave cualquiera")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");

        // SISTEMA no se modifica: ni contador ni bloqueo. El intento igual queda en la bitácora.
        (await Api.EscalarAsync<string>(fila, Ct)).ShouldBe(antes);
        (await EventosAsync(1, TiposEventoSeguridad.LoginFallido)).ShouldBe(6);
    }
}
