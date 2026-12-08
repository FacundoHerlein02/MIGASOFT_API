using System.Net;
using BizSeguridad.Domain;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Carreras entre un login o un cambio de clave que ya verificó la clave y otra operación de seguridad que se mete en
/// el medio. El request se detiene en la verificación (<see cref="HasherConPausa"/>): leyó al usuario con su
/// SecurityStamp, y al guardar tiene que darse cuenta de que el usuario cambió.
/// </summary>
public class CarrerasSeguridadTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string RutaClaveActual = "MIGASOFT/usuarios/actual/clave";
    private const string ClaveNueva = "harina 0000 leudante";

    private Task<RespuestaApi> CambiarClaveAsync(string token) =>
        Api.PutAsync(RutaClaveActual, new { claveActual = Clave, claveNueva = ClaveNueva }, Ct, token);

    private Task<int> SesionesAbiertasAsync(int usuarioId) => Api.EscalarAsync<int>(
        $"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {usuarioId} AND UsadoDateUtc IS NULL AND RevocadoDateUtc IS NULL", Ct);

    [Fact]
    public async Task Un_reseteo_en_medio_de_un_cambio_de_clave_no_queda_pisado()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var token = await TokenAsync("ana.caja");
        await CrearConClaveAsync("jefa", [await GrupoIdAsync(Administradores)]);
        var admin = await TokenAsync("jefa");

        var pausa = Api.Hasher.PausarProximaVerificacion();
        var cambio = CambiarClaveAsync(token);
        await pausa.LlegoAsync(Ct);
        var temporal = (await Api.PostAsync($"{RutaUsuarios}/{id}/reseteos-clave", null, Ct, admin))
            .Debe(HttpStatusCode.Created).Data.GetProperty("claveTemporal").GetString()!;
        pausa.Seguir();

        (await cambio).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        // Manda el reseteo: sigue la temporal, la tiene que cambiar, y la clave que eligió el cambio no entra.
        (await Api.EscalarAsync<bool>($"SELECT DebeCambiarClave FROM Usuario WHERE Id = {id}", Ct)).ShouldBeTrue();
        (await IngresarAsync("ana.caja", temporal)).Debe(HttpStatusCode.Created);
        (await IngresarAsync("ana.caja", ClaveNueva)).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
    }

    [Fact]
    public async Task Un_login_en_medio_de_un_cambio_de_clave_no_deja_una_sesion_abierta()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var enCaja = await IniciarAsync("ana.caja");

        // Alguien entra con la clave vieja justo cuando ella la cambia (p. ej. porque se la robaron).
        var pausa = Api.Hasher.PausarProximaVerificacion();
        var intruso = IngresarAsync("ana.caja");
        await pausa.LlegoAsync(Ct);
        (await CambiarClaveAsync(enCaja.Acceso)).Debe(HttpStatusCode.OK);
        pausa.Seguir();

        (await intruso).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        (await SesionesAbiertasAsync(id)).ShouldBe(1);
        (await EventosAsync(id, TiposEventoSeguridad.LoginRechazado)).ShouldBe(1);
        (await IngresarAsync("ana.caja", ClaveNueva)).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Un_login_en_medio_de_un_cierre_de_sesiones_no_deja_una_sesion_abierta()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        await CrearConClaveAsync("jefa", [await GrupoIdAsync(Administradores)]);
        var admin = await TokenAsync("jefa");

        var pausa = Api.Hasher.PausarProximaVerificacion();
        var login = IngresarAsync("ana.caja");
        await pausa.LlegoAsync(Ct);
        (await Api.DeleteAsync($"{RutaUsuarios}/{id}/sesiones", Ct, admin)).Debe(HttpStatusCode.OK);
        pausa.Seguir();

        (await login).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        (await SesionesAbiertasAsync(id)).ShouldBe(0);
        (await EventosAsync(id, TiposEventoSeguridad.LoginRechazado)).ShouldBe(1);
    }

    [Fact]
    public async Task Un_login_que_verifico_la_clave_antes_de_un_bloqueo_no_lo_levanta()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();

        // Mientras este login verifica, otros intentos en paralelo llegan al máximo y lo bloquean.
        var pausa = Api.Hasher.PausarProximaVerificacion();
        var login = IngresarAsync("ana.caja");
        await pausa.LlegoAsync(Ct);
        await Api.EjecutarSqlAsync(
            $"UPDATE Usuario SET BloqueadoHastaDateUtc = DATEADD(MINUTE, 15, SYSUTCDATETIME()) WHERE Id = {id}", Ct);
        pausa.Seguir();

        (await login).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM Usuario WHERE Id = {id} AND BloqueadoHastaDateUtc IS NOT NULL", Ct)).ShouldBe(1);
        (await SesionesAbiertasAsync(id)).ShouldBe(0);
        (await EventosAsync(id, TiposEventoSeguridad.LoginRechazado)).ShouldBe(1);
    }
}
