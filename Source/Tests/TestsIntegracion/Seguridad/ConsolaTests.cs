using System.Net;
using ApiWeb.Consola;
using BizSeguridad.Domain;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// Los comandos de consola (ApiWeb crear-admin / resetear-clave) contra la base de tests: lo que imprimen, el código
/// de salida y lo que queda guardado. La clave temporal que imprimen sirve para entrar, con el token restringido.
/// </summary>
public class ConsolaTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string ClaveNueva = "harina 0000 leudante";
    private const string PrefijoClave = "Clave temporal: ";

    private sealed record Salida(int Codigo, string Texto, string Errores)
    {
        public string Clave => Texto.Split(Environment.NewLine).Single(l => l.StartsWith(PrefijoClave))[PrefijoClave.Length..];
    }

    private async Task<Salida> CorrerAsync(params string[] args)
    {
        using var salida = new StringWriter();
        using var errores = new StringWriter();
        var codigo = await ComandosConsola.EjecutarAsync(args, Api.Servicios, salida, errores, Ct);
        return new Salida(codigo, salida.ToString(), errores.ToString());
    }

    private Task<int> UsuariosAsync(string condicion) =>
        Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Usuario WHERE {condicion}", Ct);

    // El evento lo firma SISTEMA y el Detalle dice quién corrió el comando y dónde.
    private Task<int> EventosDeConsolaAsync(int usuarioId, string tipo) => Api.EscalarAsync<int>($"""
        SELECT COUNT(*) FROM UsuarioEventoSeguridad
        WHERE UsuarioId = {usuarioId} AND Tipo = '{tipo}' AND ActorUserId = {UsuarioSistema.Id}
          AND Detalle = '{OrigenConsola.Describir($"{Environment.UserDomainName}\\{Environment.UserName}", Environment.MachineName)}'
        """, Ct);

    [Fact]
    public async Task Crear_admin_deja_un_administrador_que_entra_con_la_temporal_y_tiene_que_cambiarla()
    {
        var corrida = await CorrerAsync("crear-admin", "ana.admin", "Ana", "Admin");

        corrida.Codigo.ShouldBe(ComandosConsola.Ok);
        corrida.Errores.ShouldBeEmpty();
        corrida.Texto.ShouldContain("Administrador ana.admin creado.");
        var id = await Api.EscalarAsync<int>("SELECT Id FROM Usuario WHERE NombreUsuario = 'ana.admin'", Ct);
        (await UsuariosAsync($"""
            Id = {id} AND Nombre = 'Ana' AND Apellido = 'Admin' AND Activo = 1 AND DebeCambiarClave = 1
              AND ClaveHash IS NOT NULL AND CreateUserId = {UsuarioSistema.Id}
              AND EXISTS (SELECT 1 FROM UsuarioGrupo ug JOIN Grupo g ON g.Id = ug.GrupoId
                          WHERE ug.UsuarioId = Usuario.Id AND ug.IsDeleted = 0 AND g.Codigo = '{Administradores}')
            """)).ShouldBe(1);
        (await EventosDeConsolaAsync(id, TiposEventoSeguridad.Alta)).ShouldBe(1);

        // Con la temporal entra, pero hasta cambiarla no puede administrar.
        var temporal = await TokenAsync("ana.admin", corrida.Clave);
        (await Api.PostAsync($"{RutaUsuarios}/{id}/reseteos-clave", null, Ct, temporal))
            .Debe(HttpStatusCode.Forbidden, "SEG_DEBE_CAMBIAR_CLAVE");
        var cambio = (await Api.PutAsync("MIGASOFT/usuarios/actual/clave",
            new { claveActual = corrida.Clave, claveNueva = ClaveNueva }, Ct, temporal)).Debe(HttpStatusCode.OK);

        var otro = (await CrearUsuarioAsync("beto.caja")).GetProperty("id").GetInt32();
        (await Api.PostAsync($"{RutaUsuarios}/{otro}/reseteos-clave", null, Ct, cambio.Data.GetProperty("accessToken").GetString()))
            .Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Con_un_administrador_activo_crear_admin_falla_y_no_crea_nada()
    {
        (await CorrerAsync("crear-admin", "ana.admin", "Ana", "Admin")).Codigo.ShouldBe(ComandosConsola.Ok);

        var segunda = await CorrerAsync("crear-admin", "beto.admin", "Beto", "Admin");

        segunda.Codigo.ShouldBe(ComandosConsola.Fallo);
        segunda.Errores.ShouldContain("SEG_ADMINISTRADOR_EXISTENTE");
        segunda.Texto.ShouldBeEmpty();
        (await UsuariosAsync("NombreUsuario = 'beto.admin'")).ShouldBe(0);
    }

    [Theory]
    [InlineData("crear-admin", "ana admin", "Ana", "Admin")]
    [InlineData("crear-admin", "ana.admin", "", "Admin")]
    [InlineData("crear-admin", "ana.admin", "Ana")]
    [InlineData("resetear-clave")]
    [InlineData("resetear-clave", "ana", "de más")]
    public async Task Con_argumentos_mal_no_hace_nada_y_sale_con_uso_incorrecto(params string[] args)
    {
        var corrida = await CorrerAsync(args);

        corrida.Codigo.ShouldBe(ComandosConsola.UsoIncorrecto);
        corrida.Errores.ShouldNotBeEmpty();
        corrida.Texto.ShouldBeEmpty();
        (await UsuariosAsync("Id > 3")).ShouldBe(0);
    }

    [Fact]
    public void Solo_crear_admin_y_resetear_clave_evitan_que_arranque_el_servidor_web()
    {
        ComandosConsola.EsComando(["crear-admin"]).ShouldBeTrue();
        ComandosConsola.EsComando(["resetear-clave", "ana"]).ShouldBeTrue();
        ComandosConsola.EsComando([]).ShouldBeFalse();
        ComandosConsola.EsComando(["--urls", "http://localhost:5000"]).ShouldBeFalse();
        ComandosConsola.EsComando(["CREAR-ADMIN"]).ShouldBeFalse();
    }

    [Fact]
    public async Task Resetear_clave_desbloquea_cierra_las_sesiones_y_la_temporal_reemplaza_a_la_anterior()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var sesion = await IniciarAsync("ana.caja");
        await Api.EjecutarSqlAsync(
            $"UPDATE Usuario SET IntentosFallidos = 0, BloqueadoHastaDateUtc = DATEADD(MINUTE, 10, SYSUTCDATETIME()) WHERE Id = {id}", Ct);

        var corrida = await CorrerAsync("resetear-clave", "ana.caja");

        corrida.Codigo.ShouldBe(ComandosConsola.Ok);
        corrida.Errores.ShouldBeEmpty();
        (await Api.GetAsync(RutaSesionActual, Ct, sesion.Acceso)).Debe(HttpStatusCode.Unauthorized, "SEG_SESION_INVALIDA");
        (await IngresarAsync("ana.caja")).Debe(HttpStatusCode.Unauthorized, "SEG_CREDENCIALES_INVALIDAS");
        var ingreso = (await IngresarAsync("ana.caja", corrida.Clave)).Debe(HttpStatusCode.Created);
        ingreso.Data.GetProperty("usuario").GetProperty("debeCambiarClave").GetBoolean().ShouldBeTrue();
        (await EventosDeConsolaAsync(id, TiposEventoSeguridad.ReseteoClave)).ShouldBe(1);
    }

    [Theory]
    [InlineData("nadie", "SEG_USUARIO_NO_ENCONTRADO")]
    [InlineData("SISTEMA", "SEG_USUARIO_SISTEMA")]
    public async Task Resetear_clave_de_un_usuario_inexistente_o_de_SISTEMA_falla(string usuario, string codigo)
    {
        var corrida = await CorrerAsync("resetear-clave", usuario);

        corrida.Codigo.ShouldBe(ComandosConsola.Fallo);
        corrida.Errores.ShouldContain(codigo);
        corrida.Texto.ShouldBeEmpty();
        (await EventosAsync(UsuarioSistema.Id, TiposEventoSeguridad.ReseteoClave)).ShouldBe(0);
    }

    [Fact]
    public async Task La_clave_temporal_no_queda_en_el_log()
    {
        var id = (await CrearConClaveAsync("ana.caja")).GetProperty("id").GetInt32();
        var porConsola = await CorrerAsync("resetear-clave", "ana.caja");
        porConsola.Codigo.ShouldBe(ComandosConsola.Ok);
        await CrearConClaveAsync("jefa", [await GrupoIdAsync(Administradores)]);
        var porApi = (await Api.PostAsync($"{RutaUsuarios}/{id}/reseteos-clave", null, Ct, await TokenAsync("jefa")))
            .Debe(HttpStatusCode.Created).Data.GetProperty("claveTemporal").GetString()!;

        var log = await LogTests.LeerAsync(Api.Servicios, Ct);

        log.ShouldNotContain(porConsola.Clave);
        log.ShouldNotContain(porApi);
    }
}
