using System.Net;
using TestsIntegracion.Infraestructura;

namespace TestsIntegracion.CuentasCorrientes;

/// <summary>POST: autorizar a un cliente registrado a comprar con la cuenta del titular.</summary>
public class AltaAutorizadoTests(ApiFixture api) : PruebaAutorizado(api)
{
    [Fact]
    public async Task Alta_valida_devuelve_201_con_la_URL_del_autorizado_activo_y_sin_deuda()
    {
        var alta = (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = ClienteAutorizable, observaciones = "Hijo" }))
            .Debe(HttpStatusCode.Created);

        alta.RutaCreada.ShouldBe($"{RutaAutorizados(CuentaId)}/{alta.Id}");
        var guardado = (await Api.GetAsync(alta.RutaCreada, Ct)).Debe(HttpStatusCode.OK).Data;
        guardado.GetProperty("cuentaCorrienteId").GetInt32().ShouldBe(CuentaId);
        guardado.GetProperty("clienteId").GetInt32().ShouldBe(ClienteAutorizable);
        guardado.GetProperty("clienteRazonSocial").GetString().ShouldBe(RazonSocial("A01"));
        guardado.GetProperty("observaciones").GetString().ShouldBe("Hijo");
        guardado.GetProperty("activo").GetBoolean().ShouldBeTrue();
        guardado.GetProperty("deuda").GetDecimal().ShouldBe(0m);
        guardado.GetProperty("rowVersion").GetString().ShouldNotBeNullOrEmpty();
        (await Api.EscalarAsync<int>($"SELECT CreateUserId FROM ClienteCuentaCorrienteAutorizado WHERE Id = {alta.Id}", Ct))
            .ShouldBe(Usuario);
    }

    [Fact]
    public async Task En_una_cuenta_inexistente_devuelve_404()
    {
        (await AutorizarAsync(Inexistente, new { userId = Usuario, clienteId = ClienteAutorizable }))
            .Debe(HttpStatusCode.NotFound, "CCT_NO_ENCONTRADA");
    }

    [Fact]
    public async Task Un_cliente_inexistente_o_borrado_devuelve_400()
    {
        await BorrarClienteEnLaBaseAsync(ClienteAutorizable);

        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = Inexistente }))
            .Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE");
        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = ClienteAutorizable }))
            .Debe(HttpStatusCode.BadRequest, "CCT_REFERENCIA_INEXISTENTE");

        (await AutorizadosVivosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task El_titular_no_puede_ser_autorizado_de_su_propia_cuenta()
    {
        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = Titular }))
            .Debe(HttpStatusCode.UnprocessableEntity, "CCT_AUTORIZADO_ES_TITULAR");

        (await AutorizadosVivosAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Autorizar_dos_veces_al_mismo_cliente_devuelve_409()
    {
        await CrearAutorizadoAsync();

        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = ClienteAutorizable }))
            .Debe(HttpStatusCode.Conflict, "CCT_AUTORIZADO_DUPLICADO");

        (await AutorizadosVivosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task El_mismo_cliente_puede_estar_autorizado_en_cuentas_de_distintos_titulares()
    {
        var otroTitular = await CrearClienteAsync("T02", "2312121212");
        var otraCuenta = (await CrearCuentaAsync(otroTitular, Catalogos.PesosId)).Id;
        await CrearAutorizadoAsync();

        await CrearAutorizadoAsync(cuentaId: otraCuenta);
    }

    [Fact]
    public async Task Despues_de_desvincularlo_se_lo_puede_volver_a_autorizar()
    {
        var primero = await CrearAutorizadoAsync();
        (await DesvincularAsync(primero.Id, primero.RowVersion)).Debe(HttpStatusCode.OK);

        var segundo = await CrearAutorizadoAsync();

        segundo.Id.ShouldNotBe(primero.Id);
        (await AutorizadosVivosAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Sin_usuario_sin_cliente_u_observaciones_largas_devuelve_400()
    {
        (await AutorizarAsync(CuentaId, new { userId = 0, clienteId = ClienteAutorizable }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = 0 }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");
        (await AutorizarAsync(CuentaId, new { userId = Usuario, clienteId = ClienteAutorizable, observaciones = new string('x', 201) }))
            .Debe(HttpStatusCode.BadRequest, "GEN_SOLICITUD_INVALIDA");

        (await AutorizadosVivosAsync()).ShouldBe(0);
    }
}
