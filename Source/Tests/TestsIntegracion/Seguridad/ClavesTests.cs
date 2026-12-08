using System.Net;
using BizSeguridad.Domain;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Cambio de la propia clave (PUT usuarios/actual/clave), reseteo por un administrador (POST usuarios/{id}/reseteos-clave),
/// cierre de todas las sesiones (DELETE usuarios/{id}/sesiones), el permiso USUARIOS_ADMINISTRAR y el token restringido
/// mientras la clave es temporal.
/// </summary>
public class ClavesTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string RutaClaveActual = "MIGASOFT/usuarios/actual/clave";
    private const string ClaveNueva = "harina 0000 leudante";
    private const int Sistema = 1;

    private Task<RespuestaApi> CambiarClaveAsync(string token, string claveActual = Clave, string claveNueva = ClaveNueva) =>
        Api.PutAsync(RutaClaveActual, new { claveActual, claveNueva }, Ct, token);

    private Task<RespuestaApi> ResetearAsync(int usuarioId, string token) =>
        Api.PostAsync($"{RutaUsuarios}/{usuarioId}/reseteos-clave", null, Ct, token);

    private Task<RespuestaApi> CerrarSesionesAsync(int usuarioId, string token) =>
        Api.DeleteAsync($"{RutaUsuarios}/{usuarioId}/sesiones", Ct, token);

    private Task<RespuestaApi> RenovarAsync(string refreshToken) =>
        Api.PostAsync($"{RutaSesiones}/renovaciones", new { refreshToken }, Ct, ApiFixture.SinToken);

    private Task<RespuestaApi> SesionActualAsync(string token) => Api.GetAsync(RutaSesionActual, Ct, token);

    private Task<T> DatoAsync<T>(string columna, int usuarioId) =>
        Api.EscalarAsync<T>($"SELECT {columna} FROM Usuario WHERE Id = {usuarioId}", Ct);

    private Task<int> EventosDeAsync(int usuarioId, string tipo, int actor) => Api.EscalarAsync<int>(
        $"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE UsuarioId = {usuarioId} AND Tipo = '{tipo}' AND ActorUserId = {actor}", Ct);

    /// <summary>Un administrador (grupo ADMINISTRADORES) con clave y sesión iniciada.</summary>
    private async Task<(int Id, string Token)> AdministradorAsync(string nombreUsuario = "jefa")
    {
        var id = (await CrearConClaveAsync(nombreUsuario, [await GrupoIdAsync(Administradores)])).GetProperty("id").GetInt32();
        return (id, await TokenAsync(nombreUsuario));
    }

    private async Task<int> UsuarioConClaveAsync(string nombreUsuario = "ana.caja") =>
        (await CrearConClaveAsync(nombreUsuario)).GetProperty("id").GetInt32();

    [Fact]
    public async Task Cambiar_la_clave_cierra_las_otras_sesiones_y_esta_sigue_con_un_token_nuevo()
    {
        var id = await UsuarioConClaveAsync();
        var enCaja = await IniciarAsync("ana.caja");
        var enDeposito = await IniciarAsync("ana.caja");

        var respuesta = (await CambiarClaveAsync(enCaja.Acceso)).Debe(HttpStatusCode.OK);

        var tokenNuevo = respuesta.Data.GetProperty("accessToken").GetString()!;
        respuesta.Data.GetProperty("usuario").GetProperty("debeCambiarClave").GetBoolean().ShouldBeFalse();
        // El SecurityStamp cambió: el token anterior ya no vale, el nuevo sí, y el refresh de esta sesión sigue sirviendo.
        (await SesionActualAsync(enCaja.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await SesionActualAsync(tokenNuevo)).Debe(HttpStatusCode.OK);
        (await RenovarAsync(enCaja.Refresh)).Debe(HttpStatusCode.Created);
        // La otra sesión quedó cerrada.
        (await SesionActualAsync(enDeposito.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await RenovarAsync(enDeposito.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");

        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        (await IngresarAsync("ana.caja", ClaveNueva)).Debe(HttpStatusCode.Created);
        (await EventosAsync(id, TiposEventoSeguridad.CambioClave)).ShouldBe(1);
    }

    [Fact]
    public async Task La_clave_nueva_cumple_la_politica_y_la_actual_tiene_que_ser_la_correcta()
    {
        var id = await UsuarioConClaveAsync();
        var token = await TokenAsync("ana.caja");

        (await CambiarClaveAsync(token, claveNueva: "corta")).Debe(HttpStatusCode.BadRequest, "SEG_CLAVE_LONGITUD");
        (await CambiarClaveAsync(token, claveNueva: "la clave de ana.caja")).Debe(HttpStatusCode.BadRequest, "SEG_CLAVE_CONTIENE_USUARIO");
        (await CambiarClaveAsync(token, claveNueva: Clave)).Debe(HttpStatusCode.BadRequest, "SEG_CLAVE_IGUAL_ACTUAL");
        (await CambiarClaveAsync(token, claveActual: "")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await CambiarClaveAsync(token, claveActual: "no es la clave"))
            .Debe(HttpStatusCode.UnprocessableEntity, "SEG_CLAVE_ACTUAL_INCORRECTA");

        // La actual incorrecta cuenta como intento fallido; nada más cambió.
        (await DatoAsync<int>("IntentosFallidos", id)).ShouldBe(1);
        (await SesionActualAsync(token)).Debe(HttpStatusCode.OK);
        (await Api.PutAsync(RutaClaveActual, new { claveActual = Clave, claveNueva = ClaveNueva }, Ct, ApiFixture.SinToken))
            .Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
    }

    [Fact]
    public async Task Probar_claves_actuales_con_un_token_bloquea_al_usuario()
    {
        await UsuarioConClaveAsync();
        var token = await TokenAsync("ana.caja");

        for (var i = 0; i < 4; i++)
            (await CambiarClaveAsync(token, claveActual: $"intento {i} fallido")).Debe(HttpStatusCode.UnprocessableEntity);

        (await CambiarClaveAsync(token, claveActual: "quinto intento")).Debe(HttpStatusCode.Unauthorized, "SEG_USUARIO_BLOQUEADO");
        // Bloqueado, ni la actual correcta sirve.
        (await CambiarClaveAsync(token)).Debe(HttpStatusCode.Unauthorized, "SEG_USUARIO_BLOQUEADO");
        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_USUARIO_BLOQUEADO");
    }

    [Fact]
    public async Task El_reseteo_da_una_temporal_y_el_usuario_solo_puede_cambiarla_antes_de_trabajar()
    {
        var (adminId, tokenAdmin) = await AdministradorAsync();
        var id = await UsuarioConClaveAsync();
        var sesion = await IniciarAsync("ana.caja");
        await Api.EjecutarSqlAsync(
            $"UPDATE Usuario SET IntentosFallidos = 3, BloqueadoHastaDateUtc = DATEADD(MINUTE, 10, SYSUTCDATETIME()) WHERE Id = {id}", Ct);

        var respuesta = (await ResetearAsync(id, tokenAdmin)).Debe(HttpStatusCode.Created);

        respuesta.RutaCreada.ShouldBe($"{RutaUsuarios}/{id}");
        var temporal = respuesta.Data.GetProperty("claveTemporal").GetString()!;
        temporal.Length.ShouldBe(14);
        // Le cerró las sesiones, lo desbloqueó y quedó en la bitácora con el administrador como autor.
        (await SesionActualAsync(sesion.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await RenovarAsync(sesion.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await DatoAsync<int>("IntentosFallidos", id)).ShouldBe(0);
        (await DatoAsync<int>("UpdatedUserId", id)).ShouldBe(adminId);
        (await EventosDeAsync(id, TiposEventoSeguridad.ReseteoClave, adminId)).ShouldBe(1);

        // Con la temporal entra, pero el token solo sirve para ver la sesión y cambiarla.
        var conTemporal = (await IngresarAsync("ana.caja", temporal)).Debe(HttpStatusCode.Created);
        conTemporal.Data.GetProperty("usuario").GetProperty("debeCambiarClave").GetBoolean().ShouldBeTrue();
        var tokenTemporal = conTemporal.Data.GetProperty("accessToken").GetString()!;
        (await SesionActualAsync(tokenTemporal)).Debe(HttpStatusCode.OK);
        (await Api.GetAsync("MIGASOFT/alicuotas-iva", Ct, tokenTemporal)).Debe(HttpStatusCode.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE");

        var cambio = (await CambiarClaveAsync(tokenTemporal, claveActual: temporal)).Debe(HttpStatusCode.OK);
        var tokenDefinitivo = cambio.Data.GetProperty("accessToken").GetString()!;
        (await Api.GetAsync("MIGASOFT/alicuotas-iva", Ct, tokenDefinitivo)).Debe(HttpStatusCode.OK);
        (await DatoAsync<bool>("DebeCambiarClave", id)).ShouldBeFalse();
    }

    [Fact]
    public async Task Cerrar_las_sesiones_de_un_usuario_corta_todos_sus_tokens_y_no_cambia_la_clave()
    {
        var (adminId, tokenAdmin) = await AdministradorAsync();
        var id = await UsuarioConClaveAsync();
        var enCaja = await IniciarAsync("ana.caja");
        var enDeposito = await IniciarAsync("ana.caja");

        (await CerrarSesionesAsync(id, tokenAdmin)).Debe(HttpStatusCode.OK);

        (await SesionActualAsync(enCaja.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await SesionActualAsync(enDeposito.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await RenovarAsync(enDeposito.Refresh)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await EventosDeAsync(id, TiposEventoSeguridad.CierreSesiones, adminId)).ShouldBe(1);
        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Created);
        // Las del administrador no se tocaron.
        (await SesionActualAsync(tokenAdmin)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sin_USUARIOS_ADMINISTRAR_no_se_resetea_ni_se_cierran_sesiones_ajenas()
    {
        var (adminId, tokenAdmin) = await AdministradorAsync();
        await UsuarioConClaveAsync();
        var tokenCajera = await TokenAsync("ana.caja");

        (await ResetearAsync(adminId, tokenCajera)).Debe(HttpStatusCode.Forbidden, "SEG_SIN_PERMISO");
        (await CerrarSesionesAsync(adminId, tokenCajera)).Debe(HttpStatusCode.Forbidden, "SEG_SIN_PERMISO");
        (await ResetearAsync(adminId, "no-es-un-token")).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await Api.DeleteAsync($"{RutaUsuarios}/{adminId}/sesiones", Ct, ApiFixture.SinToken)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");

        // Nada cambió para el administrador.
        (await SesionActualAsync(tokenAdmin)).Debe(HttpStatusCode.OK);
        (await EventosAsync(adminId, TiposEventoSeguridad.ReseteoClave)).ShouldBe(0);
    }

    [Fact]
    public async Task Quitarle_el_permiso_a_un_administrador_corta_su_acceso_con_el_mismo_token()
    {
        var (_, tokenOtro) = await AdministradorAsync("otro.admin");
        var (adminId, tokenAdmin) = await AdministradorAsync();
        var id = await UsuarioConClaveAsync();
        (await CerrarSesionesAsync(id, tokenAdmin)).Debe(HttpStatusCode.OK);

        await Api.EjecutarSqlAsync($"DELETE UsuarioGrupo WHERE UsuarioId = {adminId}", Ct);

        (await CerrarSesionesAsync(id, tokenAdmin)).Debe(HttpStatusCode.Forbidden, "SEG_SIN_PERMISO");
        (await CerrarSesionesAsync(id, tokenOtro)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Un_administrador_con_clave_temporal_tampoco_puede_administrar()
    {
        var (adminId, tokenAdmin) = await AdministradorAsync();
        var id = await UsuarioConClaveAsync();
        await Api.EjecutarSqlAsync($"UPDATE Usuario SET DebeCambiarClave = 1 WHERE Id = {adminId}", Ct);

        (await ResetearAsync(id, tokenAdmin)).Debe(HttpStatusCode.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE");
        (await CerrarSesionesAsync(id, tokenAdmin)).Debe(HttpStatusCode.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE");
        // Cerrar su propia sesión sí puede.
        (await Api.DeleteAsync(RutaSesionActual, Ct, tokenAdmin)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SISTEMA_no_se_resetea_y_un_usuario_inexistente_da_404()
    {
        var (_, tokenAdmin) = await AdministradorAsync();

        (await ResetearAsync(Sistema, tokenAdmin)).Debe(HttpStatusCode.UnprocessableEntity, "SEG_USUARIO_SISTEMA");
        (await CerrarSesionesAsync(Sistema, tokenAdmin)).Debe(HttpStatusCode.UnprocessableEntity, "SEG_USUARIO_SISTEMA");
        (await ResetearAsync(Inexistente, tokenAdmin)).Debe(HttpStatusCode.NotFound, "SEG_USUARIO_NO_ENCONTRADO");
        (await CerrarSesionesAsync(Inexistente, tokenAdmin)).Debe(HttpStatusCode.NotFound, "SEG_USUARIO_NO_ENCONTRADO");
    }
}
