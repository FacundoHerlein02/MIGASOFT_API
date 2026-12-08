using BizSeguridad.Domain;
using BizSeguridad.QueryResults;

namespace TestsUnidad.Seguridad;

/// <summary>Qué parte del menú ve un usuario según sus permisos efectivos.</summary>
public class ReglasMenuTests
{
    private static int _ultimoId;

    private static OpcionCatalogo Opcion(string codigo, string? permiso = null, OpcionCatalogo? padre = null, int orden = 0) =>
        new(Interlocked.Increment(ref _ultimoId), padre?.Id, codigo, $"Descripción de {codigo}", $"Ayuda de {codigo}",
            $"icono-{codigo}", orden, permiso);

    // El árbol en una línea (codigo[hijas,...]): el assert compara la forma entera, orden incluido.
    private static string Arbol(IReadOnlyList<OpcionMenu> nivel) =>
        string.Join(",", nivel.Select(o => o.Hijas.Count == 0 ? o.Codigo : $"{o.Codigo}[{Arbol(o.Hijas)}]"));

    [Fact]
    public void Una_opcion_se_ve_solo_con_su_permiso_y_trae_sus_datos()
    {
        var envases = Opcion("ENVASES");
        var stock = Opcion("ENVASES.STOCK", "ENVASES_VER", envases);
        var movimientos = Opcion("ENVASES.MOVIMIENTOS", "ENVASES_MOVIMIENTOS", envases);

        var menu = ReglasMenu.Visibles([envases, stock, movimientos], ["ENVASES_VER"]);

        Arbol(menu).ShouldBe("ENVASES[ENVASES.STOCK]");
        var hoja = menu.Single().Hijas.Single();
        hoja.ShouldBe(new OpcionMenu("ENVASES.STOCK", "Descripción de ENVASES.STOCK", "Ayuda de ENVASES.STOCK",
            "icono-ENVASES.STOCK", hoja.Hijas));
        menu.Single().Descripcion.ShouldBe("Descripción de ENVASES");
        menu.Single().Icono.ShouldBe("icono-ENVASES");
    }

    [Fact]
    public void Una_carpeta_sin_ninguna_hija_visible_no_se_ve()
    {
        var clientes = Opcion("CLIENTES");
        var administrar = Opcion("CLIENTES.ADMINISTRAR", "CLIENTES_VER", clientes);
        var vacia = Opcion("VACIA");
        var envases = Opcion("ENVASES");
        var stock = Opcion("ENVASES.STOCK", "ENVASES_VER", envases);

        Arbol(ReglasMenu.Visibles([clientes, administrar, vacia, envases, stock], ["ENVASES_VER"]))
            .ShouldBe("ENVASES[ENVASES.STOCK]");
    }

    [Fact]
    public void Una_carpeta_se_ve_si_la_opcion_visible_esta_varios_niveles_abajo()
    {
        var configuracion = Opcion("CONFIGURACION");
        var seguridad = Opcion("CONFIGURACION.SEGURIDAD", padre: configuracion);
        var usuarios = Opcion("CONFIGURACION.SEGURIDAD.USUARIOS", "USUARIOS_ADMINISTRAR", seguridad);
        var otraCarpeta = Opcion("CONFIGURACION.OTRA", padre: configuracion);

        Arbol(ReglasMenu.Visibles([configuracion, seguridad, usuarios, otraCarpeta], ["USUARIOS_ADMINISTRAR"]))
            .ShouldBe("CONFIGURACION[CONFIGURACION.SEGURIDAD[CONFIGURACION.SEGURIDAD.USUARIOS]]");
    }

    [Fact]
    public void Lo_que_cuelga_de_una_opcion_ausente_no_se_ve_ni_sube_a_la_raiz()
    {
        // La carpeta está inactiva o dada de baja: el repositorio no la trae, pero sí a su hija.
        var inactiva = Opcion("ARTICULOS");
        var hija = Opcion("ARTICULOS.ADMINISTRAR", "ARTICULOS_VER", inactiva);
        var suelta = Opcion("STOCK", "ARTICULOS_VER");

        Arbol(ReglasMenu.Visibles([hija, suelta], ["ARTICULOS_VER"])).ShouldBe("STOCK");
    }

    [Fact]
    public void Lo_que_cuelga_de_una_opcion_sin_permiso_no_se_ve_aunque_tenga_el_permiso_de_las_hijas()
    {
        var kardex = Opcion("KARDEX", "STOCK_VER");
        var detalle = Opcion("KARDEX.DETALLE", "ENVASES_VER", kardex);

        ReglasMenu.Visibles([kardex, detalle], ["ENVASES_VER"]).ShouldBeEmpty();
        Arbol(ReglasMenu.Visibles([kardex, detalle], ["STOCK_VER", "ENVASES_VER"])).ShouldBe("KARDEX[KARDEX.DETALLE]");
    }

    [Fact]
    public void Cada_nivel_se_ordena_por_Orden_y_a_igual_orden_por_codigo()
    {
        // Cargadas desordenadas a propósito.
        var b = Opcion("B", orden: 10);
        var b2 = Opcion("B.2", "P", b, orden: 20);
        var b1 = Opcion("B.1", "P", b, orden: 20);
        var b0 = Opcion("B.0", "P", b, orden: 5);
        var a = Opcion("A", orden: 10);
        var a1 = Opcion("A.1", "P", a);
        var z = Opcion("Z", "P", orden: 1);

        Arbol(ReglasMenu.Visibles([b, b2, b1, b0, a, a1, z], ["P"])).ShouldBe("Z,A[A.1],B[B.0,B.1,B.2]");
    }

    [Fact]
    public void Sin_permisos_el_menu_queda_vacio()
    {
        var envases = Opcion("ENVASES");
        var stock = Opcion("ENVASES.STOCK", "ENVASES_VER", envases);

        ReglasMenu.Visibles([envases, stock], []).ShouldBeEmpty();
        Arbol(ReglasMenu.Visibles([envases, stock], ["ENVASES_VER"])).ShouldBe("ENVASES[ENVASES.STOCK]");
    }

    [Fact]
    public void El_permiso_se_compara_exacto()
    {
        var stock = Opcion("ENVASES.STOCK", "ENVASES_VER");

        ReglasMenu.Visibles([stock], ["envases_ver", "ENVASES_VE"]).ShouldBeEmpty();
        Arbol(ReglasMenu.Visibles([stock], ["ENVASES_VER"])).ShouldBe("ENVASES.STOCK");
    }
}
