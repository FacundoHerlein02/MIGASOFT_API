using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Articulos;

/// <summary>GET por id y búsqueda por código, descripción o código de barras exacto.</summary>
public class ConsultaArticuloTests(ApiFixture api) : PruebaArticulo(api)
{
    [Fact]
    public async Task Get_de_un_articulo_inexistente_devuelve_404() =>
        (await Api.GetAsync($"{Ruta}/{Inexistente}", Ct)).Debe(HttpStatusCode.NotFound, "ART_NO_ENCONTRADO");

    [Fact]
    public async Task Busca_por_codigo_por_descripcion_y_por_codigo_de_barras_exacto()
    {
        var pan = (await AltaAsync(Alta("PAN01", [CodigoBarras("7790001")], descripcion: "Pan francés"))).Debe(HttpStatusCode.Created).Id;
        var miga = (await AltaAsync(Alta("MIG01", [CodigoBarras("7790002")], descripcion: "Pan de miga", unidadMedidaId: UnidadId)))
            .Debe(HttpStatusCode.Created).Id;

        (await BuscarAsync("PAN01")).ShouldBe([pan]);
        (await BuscarAsync("miga")).ShouldBe([miga]);
        // Por descripción, ordenados: "Pan de miga" antes que "Pan francés".
        (await BuscarAsync("Pan")).ShouldBe([miga, pan]);
        (await BuscarAsync("7790002")).ShouldBe([miga]);
        // El código de barras se compara entero: una parte no encuentra nada.
        (await BuscarAsync("779000")).ShouldBeEmpty();

        var fila = (await Api.GetAsync($"{Ruta}/buscar?q=MIG01&limite=10", Ct)).Debe(HttpStatusCode.OK).Data[0];
        fila.GetProperty("unidadMedidaSimbolo").GetString().ShouldBe("UN");
        fila.GetProperty("articuloTipoId").GetString().ShouldBe("P");
    }

    [Fact]
    public async Task La_busqueda_no_trae_articulos_dados_de_baja()
    {
        var alta = await CrearAsync("PAN01", CodigoBarras("7790001"));
        (await BorrarAsync(alta.GetProperty("id").GetInt32(), alta.GetProperty("rowVersion").GetString())).Debe(HttpStatusCode.OK);

        (await BuscarAsync("PAN01")).ShouldBeEmpty();
        (await BuscarAsync("7790001")).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("q=&limite=10")]
    [InlineData("q=PAN&limite=0")]
    [InlineData("q=PAN&limite=101")]
    public async Task Busqueda_sin_texto_o_con_limite_fuera_de_rango_devuelve_400(string parametros) =>
        (await Api.GetAsync($"{Ruta}/buscar?{parametros}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");

    private async Task<int[]> BuscarAsync(string texto) =>
        [.. (await Api.GetAsync($"{Ruta}/buscar?q={Uri.EscapeDataString(texto)}&limite=10", Ct)).Debe(HttpStatusCode.OK)
            .Data.EnumerateArray().Select(a => a.GetProperty("id").GetInt32())];
}
