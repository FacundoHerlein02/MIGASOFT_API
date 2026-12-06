using BizArticulos.Domain;
using static TestsUnidad.Articulos.DatosArticuloPrueba;

namespace TestsUnidad.Articulos;

/// <summary>Reglas puras de la ficha del artículo: normalización, servicio sin stock, códigos repetidos, pertenencia y búsqueda.</summary>
public class ReglasArticuloTests
{
    [Fact]
    public void Normalizar_saca_espacios_y_pasa_el_tipo_a_mayuscula()
    {
        var normalizado = ReglasArticulo.Normalizar(
            Datos(codigo: " PAN01 ", tipo: " p ", codigos: Codigo(" 7790001 ")) with { Descripcion = " Pan francés " });

        normalizado.Codigo.ShouldBe("PAN01");
        normalizado.Descripcion.ShouldBe("Pan francés");
        normalizado.ArticuloTipoId.ShouldBe("P");
        normalizado.Codigos.Single().Codigo.ShouldBe("7790001");
    }

    [Fact]
    public void Un_servicio_que_controla_stock_se_rechaza() =>
        ReglasArticulo.ValidarDatos(Datos(tipo: TiposArticulo.Servicio, controlaStock: true))
            .Errors.Select(e => e.Code).ShouldBe(["ART_SERVICIO_CONTROLA_STOCK"]);

    [Theory]
    [InlineData(TiposArticulo.Servicio, false)]
    [InlineData(TiposArticulo.Producto, true)]
    [InlineData(TiposArticulo.Producto, false)]
    public void Fuera_del_servicio_con_stock_la_combinacion_es_valida(string tipo, bool controlaStock) =>
        ReglasArticulo.ValidarDatos(Datos(tipo: tipo, controlaStock: controlaStock)).IsSuccess.ShouldBeTrue();

    [Fact]
    public void Un_codigo_cargado_dos_veces_se_rechaza_sin_distinguir_mayusculas()
    {
        var resultado = ReglasArticulo.ValidarDatos(Datos(codigos: [Codigo("ABC1"), Codigo("abc1"), Codigo("XYZ")]));

        resultado.Errors.Select(e => e.Code).ShouldBe(["ART_CODIGO_BARRAS_REPETIDO"]);
        resultado.Errors.Single().Message.ShouldContain("ABC1");
    }

    [Fact]
    public void Pertenencia_rechaza_un_id_ajeno_y_uno_repetido_y_acepta_los_nuevos()
    {
        var resultado = ReglasArticulo.ValidarPertenencia([10, 11], [10, 10, 99, 0, 0]);

        resultado.Errors.Select(e => e.Message).ShouldBe([
            "El código con id 10 no pertenece al artículo o está repetido.",
            "El código con id 99 no pertenece al artículo o está repetido."]);
    }

    [Fact]
    public void Pertenencia_acepta_los_codigos_actuales_y_los_nuevos() =>
        ReglasArticulo.ValidarPertenencia([10, 11], [11, 0]).IsSuccess.ShouldBeTrue();

    [Theory]
    [InlineData("1", 1, true)]
    [InlineData("pan", 100, true)]
    [InlineData("  ", 10, false)]
    [InlineData(null, 10, false)]
    [InlineData("pan", 0, false)]
    [InlineData("pan", 101, false)]
    public void La_busqueda_pide_texto_y_un_limite_de_1_a_100(string? texto, int limite, bool esValida) =>
        ReglasBusquedaArticulo.EsValida(texto, limite).ShouldBe(esValida);
}
