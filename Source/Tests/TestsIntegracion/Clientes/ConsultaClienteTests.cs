using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.Clientes;

/// <summary>GET por id y browse de clientes.</summary>
public class ConsultaClienteTests(ApiFixture api) : PruebaCliente(api)
{
    [Fact]
    public async Task Get_devuelve_el_detalle_con_su_version()
    {
        var id = await CrearClienteAsync("C01", "2310101010");

        var detalle = await DetalleAsync(id);

        detalle.GetProperty("codigo").GetString().ShouldBe("C01");
        detalle.GetProperty("razonSocial").GetString().ShouldBe(RazonSocial("C01"));
        detalle.GetProperty("rowVersion").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Get_de_un_cliente_inexistente_devuelve_404() =>
        (await Api.GetAsync($"{Ruta}/{Inexistente}", Ct)).Debe(HttpStatusCode.NotFound, "CLI_NO_ENCONTRADO");

    [Fact]
    public async Task Browse_encuentra_por_codigo()
    {
        var id = await CrearClienteAsync("C01", "2310101010");
        await CrearClienteAsync("X02", "2311111111");

        var respuesta = (await Api.GetAsync($"{Ruta}/buscar?q=C01&limite=10", Ct)).Debe(HttpStatusCode.OK);

        respuesta.Data.EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ShouldBe([id]);
    }

    [Theory]
    [InlineData("q=C&limite=10")]
    [InlineData("q=C01&limite=0")]
    public async Task Browse_con_texto_corto_o_sin_limite_devuelve_400(string parametros) =>
        (await Api.GetAsync($"{Ruta}/buscar?{parametros}", Ct)).Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");
}
