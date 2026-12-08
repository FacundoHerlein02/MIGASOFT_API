using System.Net;
using System.Text.Json;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Seguridad;

/// <summary>
/// GET usuarios/actual/menu: el árbol de opciones de la semilla de Opcion filtrado por los permisos efectivos de la
/// sesión. Sin token (401) y con clave temporal (403) lo cubre AutorizacionTests, como a todo endpoint.
/// </summary>
public class MenuTests(ApiFixture api) : PruebaSeguridad(api)
{
    private const string RutaMenu = "MIGASOFT/usuarios/actual/menu";

    private const string MenuCompleto =
        "CLIENTES[CLIENTES.ADMINISTRAR],CUENTAS_CORRIENTES[CUENTAS_CORRIENTES.ADMINISTRAR],"
        + "ENVASES[ENVASES.ADMINISTRAR,ENVASES.MOVIMIENTOS,ENVASES.STOCK,ENVASES.CONSULTA_MOVIMIENTOS],"
        + "ARTICULOS[ARTICULOS.ADMINISTRAR],CONFIGURACION[CONFIGURACION.USUARIOS]";

    // Lo único de la semilla de Opcion que cambia un test (Respawn no limpia esa tabla).
    private const string RestaurarSemilla = """
        UPDATE Opcion SET Activo = 1 WHERE Codigo = 'ENVASES';
        UPDATE Opcion SET IsDeleted = 0 WHERE Codigo = 'CLIENTES.ADMINISTRAR';
        """;

    // También al empezar: si una corrida se cortó en el medio de ese test (sin llegar a su finally), no arrastra la falla.
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Api.EjecutarSqlAsync(RestaurarSemilla, Ct);
    }

    private async Task<JsonElement> MenuAsync(string token) =>
        (await Api.GetAsync(RutaMenu, Ct, token)).Debe(HttpStatusCode.OK).Data;

    // El árbol en una línea (codigo[hijas,...]): el assert compara la forma entera, orden incluido.
    private static string Arbol(JsonElement nivel) => string.Join(",", nivel.EnumerateArray().Select(o =>
        o.GetProperty("hijas").GetArrayLength() == 0
            ? o.GetProperty("codigo").GetString()
            : $"{o.GetProperty("codigo").GetString()}[{Arbol(o.GetProperty("hijas"))}]"));

    private async Task<object[]> PermitidosAsync(params string[] codigos)
    {
        var excepciones = new List<object>();
        foreach (var codigo in codigos)
            excepciones.Add(new { permisoId = await PermisoIdAsync(codigo), permitido = true });
        return [.. excepciones];
    }

    [Fact]
    public async Task Con_solo_ENVASES_VER_ve_la_carpeta_de_envases_con_sus_tres_consultas()
    {
        await CrearConClaveAsync("ana.caja", excepciones: await PermitidosAsync("ENVASES_VER"));

        var menu = await MenuAsync(await TokenAsync("ana.caja"));

        Arbol(menu).ShouldBe("ENVASES[ENVASES.ADMINISTRAR,ENVASES.STOCK,ENVASES.CONSULTA_MOVIMIENTOS]");
        var carpeta = menu[0];
        carpeta.GetProperty("descripcion").GetString().ShouldBe("Envases");
        var stock = carpeta.GetProperty("hijas")[1];
        stock.GetProperty("descripcion").GetString().ShouldBe("Consultar stock de envases");
        stock.GetProperty("tooltip").ValueKind.ShouldBe(JsonValueKind.Null);
        stock.GetProperty("icono").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Un_administrador_ve_todo_el_menu_y_sin_permisos_no_se_ve_nada()
    {
        await CrearConClaveAsync("beto.nada");

        Arbol(await MenuAsync(await TokenAdministradorAsync())).ShouldBe(MenuCompleto);
        (await MenuAsync(await TokenAsync("beto.nada"))).GetArrayLength().ShouldBe(0);
    }

    // Codigo → Descripcion de todo el menú, en el orden en que viene: es el texto que muestra la UI, con sus tildes.
    private static IEnumerable<string> Descripciones(JsonElement nivel) => nivel.EnumerateArray().SelectMany(o =>
        Descripciones(o.GetProperty("hijas")).Prepend($"{o.GetProperty("codigo").GetString()}={o.GetProperty("descripcion").GetString()}"));

    [Fact]
    public async Task El_menu_muestra_las_descripciones_con_tildes()
    {
        Descripciones(await MenuAsync(await TokenAdministradorAsync())).ShouldBe([
            "CLIENTES=Clientes", "CLIENTES.ADMINISTRAR=Administrar clientes",
            "CUENTAS_CORRIENTES=Cuentas corrientes", "CUENTAS_CORRIENTES.ADMINISTRAR=Administrar cuentas",
            "ENVASES=Envases", "ENVASES.ADMINISTRAR=Administrar envases", "ENVASES.MOVIMIENTOS=Movimientos de envases",
            "ENVASES.STOCK=Consultar stock de envases", "ENVASES.CONSULTA_MOVIMIENTOS=Consultar movimientos de envases",
            "ARTICULOS=Artículos", "ARTICULOS.ADMINISTRAR=Administrar artículos",
            "CONFIGURACION=Configuración", "CONFIGURACION.USUARIOS=Usuarios"]);
    }

    [Fact]
    public async Task Quitar_un_permiso_lo_saca_del_menu_en_el_proximo_pedido_con_el_mismo_token()
    {
        var usuario = await CrearConClaveAsync("ana.caja", excepciones: await PermitidosAsync("ENVASES_VER", "ENVASES_MOVIMIENTOS"));
        var token = await TokenAsync("ana.caja");
        Arbol(await MenuAsync(token))
            .ShouldBe("ENVASES[ENVASES.ADMINISTRAR,ENVASES.MOVIMIENTOS,ENVASES.STOCK,ENVASES.CONSULTA_MOVIMIENTOS]");

        (await ModificarUsuarioAsync(await UsuarioAsync(usuario.GetProperty("id").GetInt32()),
            excepciones: await PermitidosAsync("ENVASES_MOVIMIENTOS"))).Debe(HttpStatusCode.OK);

        Arbol(await MenuAsync(token)).ShouldBe("ENVASES[ENVASES.MOVIMIENTOS]");
    }

    [Fact]
    public async Task Una_opcion_inactiva_o_dada_de_baja_no_se_ve_ni_lo_que_cuelga_de_ella()
    {
        var token = await TokenAdministradorAsync();
        // Opcion tiene semilla y Respawn no la limpia: se deja como estaba aunque el test falle.
        try
        {
            await Api.EjecutarSqlAsync("""
                UPDATE Opcion SET Activo = 0 WHERE Codigo = 'ENVASES';
                UPDATE Opcion SET IsDeleted = 1 WHERE Codigo = 'CLIENTES.ADMINISTRAR';
                """, Ct);

            // Sin ENVASES desaparecen sus cuatro hijas; CLIENTES queda sin hijas y desaparece como carpeta.
            Arbol(await MenuAsync(token)).ShouldBe(
                "CUENTAS_CORRIENTES[CUENTAS_CORRIENTES.ADMINISTRAR],ARTICULOS[ARTICULOS.ADMINISTRAR],CONFIGURACION[CONFIGURACION.USUARIOS]");
        }
        finally
        {
            await Api.EjecutarSqlAsync(RestaurarSemilla, Ct);
        }

        Arbol(await MenuAsync(token)).ShouldBe(MenuCompleto);
    }
}
