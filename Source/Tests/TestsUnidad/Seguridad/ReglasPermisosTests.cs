using BizSeguridad.Domain;
using BizSeguridad.QueryResults;

namespace TestsUnidad.Seguridad;

/// <summary>La única definición de "tener un permiso" y la validación de lo que se asigna.</summary>
public class ReglasPermisosTests
{
    [Theory]
    [InlineData(false, null, false, null)]
    [InlineData(true, null, true, OrigenesPermiso.Grupo)]
    [InlineData(false, true, true, OrigenesPermiso.Permitido)]
    [InlineData(true, true, true, OrigenesPermiso.Permitido)]
    [InlineData(true, false, false, OrigenesPermiso.Denegado)]
    [InlineData(false, false, false, OrigenesPermiso.Denegado)]
    public void El_denegar_individual_gana_y_el_permitir_individual_suma(
        bool otorgadoPorGrupo, bool? excepcion, bool efectivo, string? origen)
    {
        ReglasPermisos.EsEfectivo(otorgadoPorGrupo, excepcion).ShouldBe(efectivo);
        ReglasPermisos.Origen(otorgadoPorGrupo, excepcion).ShouldBe(origen);
    }

    [Fact]
    public void Alguien_lo_tiene_solo_si_algun_acceso_es_efectivo()
    {
        ReglasPermisos.AlguienLoTiene([new AccesoPermiso(1, true, false), new AccesoPermiso(2, false, null)]).ShouldBeFalse();
        ReglasPermisos.AlguienLoTiene([new AccesoPermiso(1, true, false), new AccesoPermiso(2, false, true)]).ShouldBeTrue();
        ReglasPermisos.AlguienLoTiene([]).ShouldBeFalse();
    }

    [Fact]
    public void Grupos_y_permisos_repetidos_se_rechazan_todos_juntos()
    {
        var resultado = ReglasPermisos.ValidarAsignaciones([5, 3, 5, 3],
            [new ExcepcionPermiso(9, true), new ExcepcionPermiso(9, false)]);

        resultado.Errors.Select(e => e.Code).ShouldBe(["SEG_GRUPO_REPETIDO", "SEG_GRUPO_REPETIDO", "SEG_PERMISO_REPETIDO"]);
        resultado.Errors.Select(e => e.Message).ShouldContain(m => m.Contains("id 3"));
        ReglasPermisos.ValidarAsignaciones([1, 2], [new ExcepcionPermiso(3, true)]).IsSuccess.ShouldBeTrue();
        ReglasPermisos.ValidarPermisos([4, 4]).Errors.Single().Code.ShouldBe("SEG_PERMISO_REPETIDO");
    }

    [Fact]
    public void Cambiaron_accesos_compara_sin_importar_el_orden()
    {
        var usuario = Usuario([new GrupoAsignado(1, "A", "A"), new GrupoAsignado(2, "B", "B")],
            [new ExcepcionAsignada(7, "X", "X", true)]);

        ReglasPermisos.CambiaronAccesos(usuario, [2, 1], [new ExcepcionPermiso(7, true)]).ShouldBeFalse();
        ReglasPermisos.CambiaronAccesos(usuario, [1], [new ExcepcionPermiso(7, true)]).ShouldBeTrue();
        ReglasPermisos.CambiaronAccesos(usuario, [1, 2], [new ExcepcionPermiso(7, false)]).ShouldBeTrue();
        ReglasPermisos.CambiaronAccesos(usuario, [1, 2], []).ShouldBeTrue();
    }

    [Fact]
    public void La_descripcion_de_accesos_se_recorta_al_largo_de_la_columna()
    {
        ReglasPermisos.DescribirAccesos(Usuario([], [])).ShouldBe("Grupos: ninguno. Permitidos: ninguno. Denegados: ninguno.");

        var muchos = Enumerable.Range(1, 60).Select(i => new GrupoAsignado(i, $"GRUPO_{i:00}", "G")).ToList();
        var descripcion = ReglasPermisos.DescribirAccesos(Usuario(muchos, []));
        descripcion.Length.ShouldBe(ReglasPermisos.LargoMaximoDetalle);
        descripcion.ShouldEndWith("...");
    }

    internal static UsuarioDetalle Usuario(
        IReadOnlyList<GrupoAsignado> grupos, IReadOnlyList<ExcepcionAsignada> excepciones, int id = 10, bool activo = true,
        bool esSistema = false) =>
        new(id, "usuario", "Ana", "Pérez", null, activo, esSistema, false, true, null, null, grupos, excepciones, [1, 2, 3]);
}
