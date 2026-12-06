using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>GET: autorizados de una cuenta y la deuda de cada uno (solo lo que compró él en esa cuenta).</summary>
public class ConsultaAutorizadoTests(ApiFixture api) : PruebaAutorizado(api)
{
    [Fact]
    public async Task La_lista_trae_los_autorizados_vigentes_de_la_cuenta_ordenados_por_razon_social()
    {
        var otro = await CrearClienteAsync("A00", "2312121212");
        var desvinculado = await CrearClienteAsync("A02", "2313131313");
        await CrearAutorizadoAsync();
        await CrearAutorizadoAsync(otro);
        var baja = await CrearAutorizadoAsync(desvinculado);
        (await DesvincularAsync(baja.Id, baja.RowVersion)).Debe(HttpStatusCode.OK);

        var lista = (await ListarAsync()).Debe(HttpStatusCode.OK).Data;

        lista.EnumerateArray().Select(a => a.GetProperty("clienteId").GetInt32()).ShouldBe([otro, ClienteAutorizable]);
    }

    [Fact]
    public async Task Cuenta_sin_autorizados_devuelve_lista_vacia_y_cuenta_inexistente_404()
    {
        (await ListarAsync()).Debe(HttpStatusCode.OK).Data.GetArrayLength().ShouldBe(0);
        (await ListarAsync(Inexistente)).Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");
    }

    [Fact]
    public async Task Un_autorizado_pedido_desde_otra_cuenta_no_existe()
    {
        var otraCuenta = (await CrearCuentaAsync(Titular, Catalogos.DolaresId)).Id;
        var autorizado = await CrearAutorizadoAsync();

        (await GetAutorizadoAsync(autorizado.Id, otraCuenta)).Debe(HttpStatusCode.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO");
        (await GetAutorizadoAsync(Inexistente)).Debe(HttpStatusCode.NotFound, "CCT_AUTORIZADO_NO_ENCONTRADO");
    }

    [Fact]
    public async Task La_deuda_es_lo_que_compro_el_autorizado_en_la_cuenta_sin_cancelar()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("deuda").GetDecimal().ShouldBe(100m);
        (await ListarAsync()).Debe(HttpStatusCode.OK).Data[0].GetProperty("deuda").GetDecimal().ShouldBe(100m);
    }

    [Fact]
    public async Task La_deuda_del_titular_no_se_le_cuenta_al_autorizado()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, Titular, Catalogos.PesosId);

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("deuda").GetDecimal().ShouldBe(0m);
    }

    [Fact]
    public async Task Un_comprobante_anulado_no_suma_deuda_al_autorizado()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);
        await AnularDeudaAsync(CuentaId);

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("deuda").GetDecimal().ShouldBe(0m);
        (await ListarAsync()).Debe(HttpStatusCode.OK).Data[0].GetProperty("deuda").GetDecimal().ShouldBe(0m);
    }

    [Fact]
    public async Task Cuando_se_paga_la_deuda_del_autorizado_vuelve_a_cero()
    {
        var autorizado = await CrearAutorizadoAsync();
        await AgregarDeudaAsync(CuentaId, ClienteAutorizable, Catalogos.PesosId);
        await PagarDeudaAsync(CuentaId, Titular);

        (await GetAutorizadoAsync(autorizado.Id)).Debe(HttpStatusCode.OK).Data.GetProperty("deuda").GetDecimal().ShouldBe(0m);
    }
}
