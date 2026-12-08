using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>ABM de grupos y catálogo de permisos: permisos del grupo, baja solo sin usuarios y último administrador.</summary>
public class GruposTests(ApiFixture api) : PruebaSeguridad(api)
{
    [Fact]
    public async Task Alta_crea_el_grupo_con_sus_permisos()
    {
        var respuesta = (await Api.PostAsync(RutaGrupos, new
        {
            codigo = "CAJEROS",
            nombre = "Cajeros",
            descripcion = "Atención en caja",
            permisoIds = new[] { await PermisoIdAsync("CLIENTES_VER"), await PermisoIdAsync("STOCK_VER") }
        }, Ct)).Debe(HttpStatusCode.Created);

        var grupo = (await Api.GetAsync(respuesta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        grupo.GetProperty("codigo").GetString().ShouldBe("CAJEROS");
        grupo.GetProperty("activo").GetBoolean().ShouldBeTrue();
        grupo.GetProperty("cantidadUsuarios").GetInt32().ShouldBe(0);
        grupo.GetProperty("permisos").EnumerateArray().Select(p => p.GetProperty("codigo").GetString()).ShouldBe(["CLIENTES_VER", "STOCK_VER"]);
    }

    [Fact]
    public async Task El_codigo_es_unico_y_va_en_mayusculas()
    {
        await CrearGrupoAsync("CAJEROS");

        (await Api.PostAsync(RutaGrupos, new { codigo = "CAJEROS", nombre = "Otro", permisoIds = Array.Empty<int>() }, Ct))
            .Debe(HttpStatusCode.Conflict, "SEG_GRUPO_CODIGO_EN_USO");
        (await Api.PostAsync(RutaGrupos, new { codigo = "cajeros", nombre = "Otro", permisoIds = Array.Empty<int>() }, Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
    }

    [Fact]
    public async Task Modificar_reemplaza_los_permisos_y_no_cambia_el_codigo()
    {
        var id = await CrearGrupoAsync("CAJEROS", "CLIENTES_VER");
        var grupo = await GrupoAsync(id);

        var modificado = (await Api.PutAsync($"{RutaGrupos}/{id}", new
        {
            rowVersion = grupo.GetProperty("rowVersion").GetString(),
            nombre = "Caja",
            permisoIds = new[] { await PermisoIdAsync("STOCK_VER") }
        }, Ct)).Debe(HttpStatusCode.OK).Data;

        modificado.GetProperty("codigo").GetString().ShouldBe("CAJEROS");
        modificado.GetProperty("nombre").GetString().ShouldBe("Caja");
        modificado.GetProperty("permisos").EnumerateArray().Select(p => p.GetProperty("codigo").GetString()).ShouldBe(["STOCK_VER"]);
    }

    [Fact]
    public async Task No_se_da_de_baja_un_grupo_con_usuarios()
    {
        var id = await CrearGrupoAsync("CAJEROS");
        await CrearUsuarioAsync("aperez", [id]);
        var grupo = await GrupoAsync(id);
        grupo.GetProperty("cantidadUsuarios").GetInt32().ShouldBe(1);

        (await BajaAsync(id, grupo.GetProperty("rowVersion").GetString()!)).Debe((HttpStatusCode)422, "SEG_GRUPO_CON_USUARIOS");

        (await Api.GetAsync($"{RutaGrupos}/{id}", Ct)).Debe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sin_usuarios_se_da_de_baja()
    {
        var id = await CrearGrupoAsync("CAJEROS");
        var grupo = await GrupoAsync(id);

        (await BajaAsync(id, grupo.GetProperty("rowVersion").GetString()!)).Debe(HttpStatusCode.OK);

        (await Api.GetAsync($"{RutaGrupos}/{id}", Ct)).Debe(HttpStatusCode.NotFound, "SEG_GRUPO_NO_ENCONTRADO");
        (await Api.GetAsync(RutaGrupos, Ct)).Debe(HttpStatusCode.OK).Data.EnumerateArray()
            .Select(g => g.GetProperty("codigo").GetString()).ShouldBe([Administradores]);
    }

    [Fact]
    public async Task Desactivar_o_quitarle_el_permiso_al_grupo_del_unico_administrador_devuelve_422()
    {
        // El administrador que opera pasa a serlo solo por JEFES: es el único, y lo es por ese grupo.
        var id = await CrearGrupoAsync("JEFES", UsuariosAdministrar);
        (await ModificarUsuarioAsync(await UsuarioAsync(await AdministradorTestsIdAsync()), grupoIds: [id])).Debe(HttpStatusCode.OK);
        var grupo = await GrupoAsync(id);
        var permiso = await PermisoIdAsync(UsuariosAdministrar);

        (await Api.PutAsync($"{RutaGrupos}/{id}", new
        {
            rowVersion = grupo.GetProperty("rowVersion").GetString(), nombre = "Jefes", activo = false,
            permisoIds = new[] { permiso }
        }, Ct)).Debe((HttpStatusCode)422, "SEG_ULTIMO_ADMINISTRADOR");
        (await Api.PutAsync($"{RutaGrupos}/{id}", new
        {
            rowVersion = grupo.GetProperty("rowVersion").GetString(), nombre = "Jefes",
            permisoIds = Array.Empty<int>()
        }, Ct)).Debe((HttpStatusCode)422, "SEG_ULTIMO_ADMINISTRADOR");

        var actual = await GrupoAsync(id);
        actual.GetProperty("activo").GetBoolean().ShouldBeTrue();
        actual.GetProperty("permisos").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task El_catalogo_de_permisos_trae_los_sembrados_por_modulo()
    {
        var permisos = (await Api.GetAsync("MIGASOFT/permisos", Ct)).Debe(HttpStatusCode.OK).Data;

        permisos.GetArrayLength().ShouldBe(await Api.EscalarAsync<int>("SELECT COUNT(*) FROM Permiso WHERE IsDeleted = 0 AND Activo = 1", Ct));
        permisos.EnumerateArray().Single(p => p.GetProperty("codigo").GetString() == UsuariosAdministrar)
            .GetProperty("modulo").GetString().ShouldBe("Seguridad");
    }

    private Task<RespuestaApi> BajaAsync(int id, string rowVersion) =>
        Api.DeleteAsync($"{RutaGrupos}/{id}?rowVersion={Uri.EscapeDataString(rowVersion)}", Ct);
}
