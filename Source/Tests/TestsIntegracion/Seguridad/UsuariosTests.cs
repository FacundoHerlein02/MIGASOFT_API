using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// ABM de usuarios de punta a punta: lo que queda guardado, la bitácora, las sesiones que se invalidan y las reglas de
/// SISTEMA, autobaja y último administrador.
/// </summary>
public class UsuariosTests(ApiFixture api) : PruebaSeguridad(api)
{
    [Fact]
    public async Task Alta_crea_el_usuario_sin_clave_con_sus_accesos_y_lo_registra_en_la_bitacora()
    {
        var grupoId = await CrearGrupoAsync("CAJEROS", "CLIENTES_VER");
        var stockVer = await PermisoIdAsync("STOCK_VER");

        var respuesta = (await AltaUsuarioAsync("aperez", [grupoId], [new { permisoId = stockVer, permitido = true }],
            email: "ana@panaderia.com")).Debe(HttpStatusCode.Created);

        var creado = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        creado.GetProperty("nombreUsuario").GetString().ShouldBe("aperez");
        creado.GetProperty("tieneClave").GetBoolean().ShouldBeFalse();
        creado.GetProperty("debeCambiarClave").GetBoolean().ShouldBeTrue();
        creado.GetProperty("activo").GetBoolean().ShouldBeTrue();
        creado.GetProperty("grupos").EnumerateArray().Single().GetProperty("codigo").GetString().ShouldBe("CAJEROS");
        var excepcion = creado.GetProperty("excepciones").EnumerateArray().Single();
        excepcion.GetProperty("codigo").GetString().ShouldBe("STOCK_VER");
        excepcion.GetProperty("permitido").GetBoolean().ShouldBeTrue();
        // Nada que sirva para ingresar sale de la API.
        creado.TryGetProperty("claveHash", out _).ShouldBeFalse();
        creado.TryGetProperty("securityStamp", out _).ShouldBeFalse();

        var adminId = await AdministradorTestsIdAsync();
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE UsuarioId = {respuesta.Id} AND Tipo = 'ALTA' AND ActorUserId = {adminId}", Ct))
            .ShouldBe(1);
    }

    [Fact]
    public async Task El_nombre_de_un_usuario_dado_de_baja_no_se_puede_volver_a_usar()
    {
        var usuario = await CrearUsuarioAsync("jgomez");
        (await BajaUsuarioAsync(usuario)).Debe(HttpStatusCode.OK);

        (await AltaUsuarioAsync("JGOMEZ")).Debe(HttpStatusCode.Conflict, "SEG_NOMBRE_USUARIO_EN_USO");
    }

    [Fact]
    public async Task Alta_acumula_los_errores_de_grupos_y_permisos()
    {
        var stockVer = await PermisoIdAsync("STOCK_VER");

        (await AltaUsuarioAsync("aperez", [Inexistente],
            [new { permisoId = stockVer, permitido = true }, new { permisoId = stockVer, permitido = false }]))
            .Debe(HttpStatusCode.BadRequest, "SEG_PERMISO_REPETIDO", "SEG_REFERENCIA_INEXISTENTE");

        (await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Usuario WHERE NombreUsuario = 'aperez'", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Un_nombre_de_usuario_con_espacios_es_una_solicitud_invalida() =>
        (await AltaUsuarioAsync("ana perez")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

    [Fact]
    public async Task Modificar_los_accesos_reemplaza_grupos_y_excepciones_y_queda_en_la_bitacora()
    {
        var cajeros = await CrearGrupoAsync("CAJEROS", "CLIENTES_VER");
        var repositores = await CrearGrupoAsync("REPOSITORES", "STOCK_VER");
        var clientesBaja = await PermisoIdAsync("CLIENTES_BAJA");
        var stockAjustar = await PermisoIdAsync("STOCK_AJUSTAR");
        var usuario = await CrearUsuarioAsync("aperez", [cajeros], [new { permisoId = clientesBaja, permitido = true }]);

        var modificado = (await ModificarUsuarioAsync(usuario, grupoIds: [repositores],
            excepciones: [new { permisoId = clientesBaja, permitido = false }, new { permisoId = stockAjustar, permitido = true }]))
            .Debe(HttpStatusCode.OK).Data;

        modificado.GetProperty("grupos").EnumerateArray().Select(g => g.GetProperty("codigo").GetString()).ShouldBe(["REPOSITORES"]);
        modificado.GetProperty("excepciones").EnumerateArray()
            .Select(e => $"{e.GetProperty("codigo").GetString()}={e.GetProperty("permitido").GetBoolean()}")
            .ShouldBe(["CLIENTES_BAJA=False", "STOCK_AJUSTAR=True"]);
        modificado.GetProperty("rowVersion").GetString().ShouldNotBe(usuario.GetProperty("rowVersion").GetString());

        var id = usuario.GetProperty("id").GetInt32();
        // El grupo que se quitó queda dado de baja (con su historia), y pasar de permitir a denegar modifica la misma fila.
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioGrupo WHERE UsuarioId = {id} AND GrupoId = {cajeros} AND IsDeleted = 1", Ct))
            .ShouldBe(1);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioPermiso WHERE UsuarioId = {id} AND PermisoId = {clientesBaja}", Ct))
            .ShouldBe(1);
        (await Api.EscalarAsync<string>(
            $"SELECT Detalle FROM UsuarioEventoSeguridad WHERE UsuarioId = {id} AND Tipo = 'ACCESOS_MODIFICADOS'", Ct))
            .ShouldBe("Grupos: REPOSITORES. Permitidos: STOCK_AJUSTAR. Denegados: CLIENTES_BAJA.");
    }

    [Fact]
    public async Task Un_administrador_puede_renombrar_el_login_y_queda_en_la_bitacora()
    {
        var usuario = await CrearUsuarioAsync("aprez");
        var id = usuario.GetProperty("id").GetInt32();

        (await ModificarUsuarioAsync(usuario, nombreUsuario: "aperez")).Debe(HttpStatusCode.OK).Data
            .GetProperty("nombreUsuario").GetString().ShouldBe("aperez");

        var adminId = await AdministradorTestsIdAsync();
        (await Api.EscalarAsync<string>(
            $"SELECT Detalle FROM UsuarioEventoSeguridad WHERE UsuarioId = {id} AND Tipo = 'NOMBRE_USUARIO_MODIFICADO' AND ActorUserId = {adminId}",
            Ct)).ShouldBe("aprez -> aperez");
        // El nombre viejo queda libre para otro.
        (await AltaUsuarioAsync("aprez")).Debe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task No_se_puede_renombrar_a_un_login_en_uso_ni_al_de_un_dado_de_baja()
    {
        var usuario = await CrearUsuarioAsync("aperez");
        await CrearUsuarioAsync("bgomez");
        (await BajaUsuarioAsync(await CrearUsuarioAsync("cruiz"))).Debe(HttpStatusCode.OK);

        (await ModificarUsuarioAsync(usuario, nombreUsuario: "BGOMEZ")).Debe(HttpStatusCode.Conflict, "SEG_NOMBRE_USUARIO_EN_USO");
        (await ModificarUsuarioAsync(usuario, nombreUsuario: "cruiz")).Debe(HttpStatusCode.Conflict, "SEG_NOMBRE_USUARIO_EN_USO");
        (await ModificarUsuarioAsync(usuario, nombreUsuario: "a perez")).Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await UsuarioAsync(usuario.GetProperty("id").GetInt32())).GetProperty("nombreUsuario").GetString().ShouldBe("aperez");
    }

    [Fact]
    public async Task Modificar_solo_los_datos_no_registra_cambio_de_accesos_ni_de_login()
    {
        var usuario = await CrearUsuarioAsync("aperez");

        (await ModificarUsuarioAsync(usuario)).Debe(HttpStatusCode.OK);

        (await EventosAsync(usuario.GetProperty("id").GetInt32(), "ACCESOS_MODIFICADOS")).ShouldBe(0);
        (await EventosAsync(usuario.GetProperty("id").GetInt32(), "NOMBRE_USUARIO_MODIFICADO")).ShouldBe(0);
    }

    [Fact]
    public async Task Desactivar_un_usuario_le_cierra_las_sesiones_y_le_invalida_los_tokens()
    {
        var usuario = await CrearUsuarioAsync("aperez");
        var id = usuario.GetProperty("id").GetInt32();
        await AbrirSesionAsync(id);
        var stamp = await SecurityStampAsync(id);

        (await ModificarUsuarioAsync(usuario, activo: false)).Debe(HttpStatusCode.OK).Data
            .GetProperty("activo").GetBoolean().ShouldBeFalse();

        (await SecurityStampAsync(id)).ShouldNotBe(stamp);
        (await Api.EscalarAsync<int>(
            $"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id} AND RevocadoDateUtc IS NOT NULL AND MotivoRevocacion = 'SEGURIDAD'", Ct))
            .ShouldBe(1);
        (await EventosAsync(id, "DESACTIVACION")).ShouldBe(1);
    }

    [Fact]
    public async Task Nadie_puede_desactivarse_ni_darse_de_baja_a_si_mismo()
    {
        // "Sí mismo" es el usuario del token: el administrador de los tests actúa sobre su propia ficha. Con otro
        // administrador activo la guardia del último no salta: lo que frena es la autobaja.
        await CrearAdministradorAsync("admin2");
        var id = await AdministradorTestsIdAsync();
        var usuario = await UsuarioAsync(id);

        (await ModificarUsuarioAsync(usuario, activo: false)).Debe((HttpStatusCode)422, "SEG_AUTOBAJA");
        (await BajaUsuarioAsync(usuario)).Debe((HttpStatusCode)422, "SEG_AUTOBAJA");

        (await UsuarioAsync(id)).GetProperty("activo").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task El_usuario_SISTEMA_no_se_modifica_ni_se_da_de_baja()
    {
        var sistema = await UsuarioAsync(1);
        sistema.GetProperty("esSistema").GetBoolean().ShouldBeTrue();

        (await ModificarUsuarioAsync(sistema)).Debe((HttpStatusCode)422, "SEG_USUARIO_SISTEMA");
        (await BajaUsuarioAsync(sistema)).Debe((HttpStatusCode)422, "SEG_USUARIO_SISTEMA");
    }

    [Fact]
    public async Task Con_una_version_vieja_devuelve_409()
    {
        var usuario = await CrearUsuarioAsync("aperez");
        (await ModificarUsuarioAsync(usuario)).Debe(HttpStatusCode.OK);

        (await ModificarUsuarioAsync(usuario, activo: false)).Debe(HttpStatusCode.Conflict, "GEN_REGISTRO_MODIFICADO");
    }

    [Fact]
    public async Task El_unico_administrador_no_puede_quitarse_el_permiso_ni_el_grupo()
    {
        // Para modificar usuarios hay que ser administrador: la guardia salta cuando el único se quita el acceso a sí
        // mismo (desactivar o dar de baja a otro lo deja a él; desactivarse a sí mismo es SEG_AUTOBAJA).
        var id = await AdministradorTestsIdAsync();
        var admin = await UsuarioAsync(id);
        var permiso = await PermisoIdAsync(UsuariosAdministrar);

        (await ModificarUsuarioAsync(admin, excepciones: [new { permisoId = permiso, permitido = false }]))
            .Debe((HttpStatusCode)422, "SEG_ULTIMO_ADMINISTRADOR");
        (await ModificarUsuarioAsync(admin, grupoIds: [])).Debe((HttpStatusCode)422, "SEG_ULTIMO_ADMINISTRADOR");

        // Se deshizo todo: sigue con su grupo, sin excepciones y sin eventos.
        var actual = await UsuarioAsync(id);
        actual.GetProperty("grupos").GetArrayLength().ShouldBe(1);
        actual.GetProperty("excepciones").GetArrayLength().ShouldBe(0);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioEventoSeguridad WHERE UsuarioId = {id}", Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task Con_otro_administrador_activo_si_se_puede_desactivar_uno()
    {
        var admin = await CrearAdministradorAsync("admin");
        await CrearAdministradorAsync("admin2");

        (await ModificarUsuarioAsync(admin, activo: false)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Baja_borra_logicamente_cierra_las_sesiones_y_queda_en_la_bitacora()
    {
        var usuario = await CrearUsuarioAsync("aperez");
        var id = usuario.GetProperty("id").GetInt32();
        await AbrirSesionAsync(id);

        (await BajaUsuarioAsync(usuario)).Debe(HttpStatusCode.OK);

        (await Api.GetAsync($"{RutaUsuarios}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "SEG_USUARIO_NO_ENCONTRADO");
        var adminId = await AdministradorTestsIdAsync();
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM Usuario WHERE Id = {id} AND IsDeleted = 1 AND DeletedUserId = {adminId}", Ct))
            .ShouldBe(1);
        (await Api.EscalarAsync<int>($"SELECT COUNT(*) FROM UsuarioSesion WHERE UsuarioId = {id} AND RevocadoDateUtc IS NULL", Ct))
            .ShouldBe(0);
        (await EventosAsync(id, "BAJA")).ShouldBe(1);
    }

    [Fact]
    public async Task Los_permisos_del_usuario_dicen_si_los_tiene_y_de_donde_le_vienen()
    {
        var cajeros = await CrearGrupoAsync("CAJEROS", "CLIENTES_VER", "CLIENTES_ALTA");
        var inactivo = await CrearGrupoAsync("INACTIVO", "ARTICULOS_VER");
        var grupoInactivo = await GrupoAsync(inactivo);
        (await Api.PutAsync($"{RutaGrupos}/{inactivo}", new
        {
            rowVersion = grupoInactivo.GetProperty("rowVersion").GetString(),
            nombre = "Grupo INACTIVO",
            activo = false,
            permisoIds = new[] { await PermisoIdAsync("ARTICULOS_VER") }
        }, Ct)).Debe(HttpStatusCode.OK);
        var usuario = await CrearUsuarioAsync("aperez", [cajeros, inactivo], [
            new { permisoId = await PermisoIdAsync("CLIENTES_ALTA"), permitido = false },
            new { permisoId = await PermisoIdAsync("STOCK_VER"), permitido = true }]);

        var permisos = (await Api.GetAsync($"{RutaUsuarios}/{usuario.GetProperty("id").GetInt32()}/permisos", Ct))
            .Debe(HttpStatusCode.OK).Data.EnumerateArray()
            .ToDictionary(p => p.GetProperty("codigo").GetString()!);

        string Estado(string codigo) =>
            $"{permisos[codigo].GetProperty("efectivo").GetBoolean()}/{permisos[codigo].GetProperty("origen").GetString()}";
        Estado("CLIENTES_VER").ShouldBe("True/GRUPO");
        Estado("CLIENTES_ALTA").ShouldBe("False/DENEGADO");
        Estado("STOCK_VER").ShouldBe("True/PERMITIDO");
        // Un grupo inactivo no otorga nada.
        Estado("ARTICULOS_VER").ShouldBe("False/");
        permisos["CLIENTES_ALTA"].GetProperty("grupos").EnumerateArray().Select(g => g.GetString()).ShouldBe(["Grupo CAJEROS"]);
        permisos.Count.ShouldBe(await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Permiso WHERE IsDeleted = 0 AND Activo = 1", Ct));
    }

    [Fact]
    public async Task La_busqueda_trae_activos_e_inactivos_sin_SISTEMA_ni_dados_de_baja()
    {
        var activo = await CrearUsuarioAsync("aperez");
        var inactivo = await CrearUsuarioAsync("bperez");
        (await ModificarUsuarioAsync(inactivo, activo: false)).Debe(HttpStatusCode.OK);
        (await BajaUsuarioAsync(await CrearUsuarioAsync("cperez"))).Debe(HttpStatusCode.OK);

        var encontrados = (await Api.GetAsync($"{RutaUsuarios}/buscar?q=perez&limite=10", Ct)).Debe(HttpStatusCode.OK).Data;

        encontrados.EnumerateArray().Select(u => u.GetProperty("nombreUsuario").GetString()).Order().ShouldBe(["aperez", "bperez"]);
        (await Api.GetAsync($"{RutaUsuarios}/buscar?q=sis&limite=10", Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await Api.GetAsync($"{RutaUsuarios}/buscar?q=p&limite=10", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
        activo.GetProperty("activo").GetBoolean().ShouldBeTrue();
    }
}
