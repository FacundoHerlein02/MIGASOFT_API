using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>GET por id, por cliente, browse y búsqueda de titulares sin cuenta.</summary>
public class ConsultaCuentaCorrienteTests(ApiFixture api) : PruebaCuentaCorriente(api)
{
    [Fact]
    public async Task Get_por_id_devuelve_la_misma_version_que_el_alta()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        var alta = await CrearCuentaAsync(clienteId, Catalogos.PesosId);

        var respuesta = (await GetAsync(alta.Id)).Debe(HttpStatusCode.OK);

        respuesta.RowVersion.ShouldBe(alta.RowVersion);
    }

    [Fact]
    public async Task Get_de_una_cuenta_inexistente_devuelve_404() =>
        (await GetAsync(Inexistente)).Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");

    [Fact]
    public async Task Cuentas_del_cliente_trae_una_por_moneda_y_lista_vacia_si_no_tiene()
    {
        var conCuentas = await CrearClienteAsync("A01", "2310101010");
        var sinCuentas = await CrearClienteAsync("B01", "2311111111");
        await CrearCuentaAsync(conCuentas, Catalogos.PesosId);
        await CrearCuentaAsync(conCuentas, Catalogos.DolaresId);

        (await Api.GetAsync($"MIGASOFT/clientes/{conCuentas}/cuentas-corrientes", Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(2);
        (await Api.GetAsync($"MIGASOFT/clientes/{sinCuentas}/cuentas-corrientes", Ct)).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Browse_busca_por_codigo_del_titular_y_filtra_por_moneda()
    {
        var clienteId = await CrearClienteAsync("A01", "2310101010");
        await CrearCuentaAsync(clienteId, Catalogos.PesosId);
        var enDolares = await CrearCuentaAsync(clienteId, Catalogos.DolaresId);

        (await Api.GetAsync($"{Ruta}/buscar?q=A01&limite=50", Ct))
            .Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(2);

        var filtrado = (await Api.GetAsync($"{Ruta}/buscar?q=A01&limite=50&monedaId={Catalogos.DolaresId}", Ct))
            .Debe(HttpStatusCode.OK);
        filtrado.Data.EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).ShouldBe([enDolares.Id]);
    }

    [Theory]
    [InlineData("q=A&limite=50")]
    [InlineData("q=A01&limite=500")]
    [InlineData("q=A01&limite=0")]
    public async Task Browse_con_texto_corto_o_limite_fuera_de_rango_devuelve_400(string parametros) =>
        (await Api.GetAsync($"{Ruta}/buscar?{parametros}", Ct))
            .Debe(HttpStatusCode.BadRequest, "GEN_PARAMETROS_INVALIDOS");

    [Fact]
    public async Task Clientes_sin_cuenta_excluye_a_los_titulares_solo_en_esa_moneda()
    {
        var titular = await CrearClienteAsync("A01", "2310101010");
        var otro = await CrearClienteAsync("A02", "2311111111");
        (await ClientesSinCuentaAsync(Catalogos.PesosId, "A0")).ShouldBe([titular, otro], ignoreOrder: true);

        await CrearCuentaAsync(titular, Catalogos.PesosId);

        (await ClientesSinCuentaAsync(Catalogos.PesosId, "A0")).ShouldBe([otro]);
        (await ClientesSinCuentaAsync(Catalogos.DolaresId, "A0")).ShouldBe([titular, otro], ignoreOrder: true);
    }

    [Fact]
    public async Task Clientes_sin_cuenta_exige_la_moneda() =>
        (await Api.GetAsync($"{Ruta}/clientes-sin-cuenta?q=A01&limite=10", Ct)).Status.ShouldBe(HttpStatusCode.BadRequest);
}
