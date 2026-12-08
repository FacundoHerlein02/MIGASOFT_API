using System.Net;
using BizSeguridad.Domain;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Renovación (POST sesiones/renovaciones, rotación estricta sin ventana de gracia) y logout (DELETE sesiones/actual).
/// </summary>
public partial class SesionesTests
{
    private const string RutaRenovaciones = "MIGASOFT/sesiones/renovaciones";

    private Task<RespuestaApi> RenovarAsync(string refreshToken) =>
        Api.PostAsync(RutaRenovaciones, new { refreshToken }, Ct, ApiFixture.SinToken);

    // La fila de UsuarioSesion de ese refresh token (se busca por su SHA-256, como la API).
    private static string FilaDe(string refresh) =>
        $"RefreshTokenHash = HASHBYTES('SHA2_256', CAST('{refresh}' AS VARCHAR(100)))";

    private Task<int> SesionesAsync(string condicion) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE {condicion}", Ct);

    [Fact]
    public async Task Renovar_rota_el_refresh_en_la_misma_sesion_y_no_estira_el_tope()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var login = await IniciarAsync("ana.caja");

        var respuesta = (await RenovarAsync(login.Refresh)).Debe(HttpStatusCode.Created);

        respuesta.RutaCreada.ShouldBe(RutaSesionActual);
        var renovada = TokensDe(respuesta);
        renovada.Refresh.ShouldNotBe(login.Refresh);
        respuesta.Data.GetProperty("usuario").GetProperty("id").GetInt32().ShouldBe(id);

        // El anterior quedó usado; el nuevo es de la misma familia, con el mismo vencimiento y el mismo cliente.
        (await SesionesAsync($"{FilaDe(login.Refresh)} AND UsadoDateUtc IS NOT NULL")).ShouldBe(1);
        (await SesionesAsync($"""
            {FilaDe(renovada.Refresh)} AND UsadoDateUtc IS NULL AND RevocadoDateUtc IS NULL AND Cliente = '{ClienteApp}'
              AND EXISTS (SELECT 1 FROM UsuarioSesion a WHERE a.{FilaDe(login.Refresh)}
                          AND a.FamiliaId = UsuarioSesion.FamiliaId AND a.ExpiraDateUtc = UsuarioSesion.ExpiraDateUtc)
            """)).ShouldBe(1);

        (await Api.GetAsync(RutaSesionActual, Ct, renovada.Acceso)).Debe(HttpStatusCode.OK);
        (await RenovarAsync(renovada.Refresh)).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Reusar_un_refresh_ya_rotado_cierra_la_sesion_entera_y_queda_en_la_bitacora()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var login = await IniciarAsync("ana.caja");
        var renovada = TokensDe((await RenovarAsync(login.Refresh)).Debe(HttpStatusCode.Created));

        (await RenovarAsync(login.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");

        // Cae también lo que tenía el legítimo: no se sabe cuál de los dos es el ladrón.
        (await RenovarAsync(renovada.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await Api.GetAsync(RutaSesionActual, Ct, renovada.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await SesionesAsync($"{FilaDe(renovada.Refresh)} AND MotivoRevocacion = '{MotivosRevocacion.Reuso}'")).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.ReusoToken)).ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task Dos_renovaciones_a_la_vez_con_el_mismo_token_renueva_una_sola_y_se_cierra_la_sesion()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var login = await IniciarAsync("ana.caja");

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => RenovarAsync(login.Refresh)));

        var ganadora = respuestas.Where(r => r.Status == HttpStatusCode.Created).ShouldHaveSingleItem();
        respuestas.Count(r => r.Status == HttpStatusCode.Unauthorized).ShouldBe(3);
        // Estricto: el segundo uso del mismo token es un reuso, y revoca también el token que ganó.
        (await Api.GetAsync(RutaSesionActual, Ct, TokensDe(ganadora).Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await SesionesAsync($"UsuarioId = {id} AND UsadoDateUtc IS NULL AND RevocadoDateUtc IS NULL")).ShouldBe(0);
        (await EventosAsync(id, TiposEventoSeguridad.ReusoToken)).ShouldBeGreaterThanOrEqualTo(1);
    }

    [Theory]
    [InlineData("UPDATE UsuarioSesion SET CreatedDateUtc = DATEADD(HOUR, -13, SYSUTCDATETIME()), ExpiraDateUtc = DATEADD(HOUR, -1, SYSUTCDATETIME())")]
    [InlineData("UPDATE Usuario SET Activo = 0 WHERE NombreUsuario = 'ana.caja'")]
    [InlineData("UPDATE UsuarioSesion SET RevocadoDateUtc = SYSUTCDATETIME(), MotivoRevocacion = 'SEGURIDAD'")]
    public async Task Una_sesion_vencida_cerrada_o_de_un_usuario_inactivo_no_se_renueva(string cambio)
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var login = await IniciarAsync("ana.caja");
        await Api.EjecutarSqlAsync(cambio, Ct);

        (await RenovarAsync(login.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");

        // No es un reuso: el token no se había usado.
        (await EventosAsync(id, TiposEventoSeguridad.ReusoToken)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_refresh_inventado_responde_401_y_uno_vacio_400()
    {
        (await RenovarAsync(TokenRefresco.Generar())).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await RenovarAsync("")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await RenovarAsync(new string('a', 101))).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
    }

    [Fact]
    public async Task El_logout_corta_su_sesion_al_instante_y_deja_abiertas_las_otras()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var enCaja = await IniciarAsync("ana.caja");
        var enDeposito = await IniciarAsync("ana.caja");

        (await Api.DeleteAsync(RutaSesionActual, Ct, enCaja.Acceso)).Debe(HttpStatusCode.OK);

        (await Api.GetAsync(RutaSesionActual, Ct, enCaja.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await RenovarAsync(enCaja.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await SesionesAsync($"{FilaDe(enCaja.Refresh)} AND MotivoRevocacion = '{MotivosRevocacion.Logout}'")).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.Logout)).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.ReusoToken)).ShouldBe(0);

        (await Api.GetAsync(RutaSesionActual, Ct, enDeposito.Acceso)).Debe(HttpStatusCode.OK);
        (await RenovarAsync(enDeposito.Refresh)).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task El_logout_sin_token_responde_401()
    {
        (await Api.DeleteAsync(RutaSesionActual, Ct, ApiFixture.SinToken)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
    }
}
